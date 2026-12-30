using Orchestra.Component.Messenger.Event;
using Orchestra.Component.Messenger.Transport;
using Orchestra.Contracts.EventDispatcher;
using Orchestra.Contracts.Messenger;
using Orchestra.Contracts.Messenger.Stamp;

namespace Orchestra.Component.Messenger;

public sealed record WorkerOptions(
    TimeSpan? Sleep = null,
    int? MessageLimit = null,
    TimeSpan? TimeLimit = null);

public sealed class Worker(
    IReadOnlyDictionary<string, IReceiver> receivers,
    IMessageBus bus,
    IEventDispatcher? eventDispatcher = null,
    IRetryStrategy? retryStrategy = null,
    IFailedMessageTransport? failedTransport = null)
{
    private readonly IReadOnlyDictionary<string, IReceiver> _receivers = receivers ?? throw new ArgumentNullException(nameof(receivers));
    private readonly IMessageBus _bus = bus ?? throw new ArgumentNullException(nameof(bus));
    private volatile bool _shouldStop;

    public void Stop() => _shouldStop = true;

    public async Task<int> RunAsync(WorkerOptions? options = null, CancellationToken cancellationToken = default)
    {
        options ??= new WorkerOptions();
        _shouldStop = false;

        var sleep = options.Sleep ?? TimeSpan.FromMilliseconds(50);
        var startTime = DateTimeOffset.UtcNow;
        var handledCount = 0;

        if (eventDispatcher is not null)
            await eventDispatcher.DispatchAsync(new WorkerStartedEvent(this), cancellationToken: cancellationToken);

        try
        {
            while (!_shouldStop && !cancellationToken.IsCancellationRequested)
            {
                if (options.TimeLimit.HasValue && DateTimeOffset.UtcNow - startTime >= options.TimeLimit.Value)
                    break;

                var messageHandledInPass = false;

                foreach (var (receiverName, receiver) in _receivers)
                {
                    await foreach (var rawEnvelope in receiver.GetAsync(cancellationToken))
                    {
                        messageHandledInPass = true;
                        await HandleEnvelopeAsync(receiverName, receiver, rawEnvelope, cancellationToken);
                        handledCount++;

                        if (options.MessageLimit.HasValue && handledCount >= options.MessageLimit.Value)
                        {
                            _shouldStop = true;
                            break;
                        }
                    }

                    if (_shouldStop)
                        break;
                }

                if (_shouldStop)
                    break;

                if (eventDispatcher is not null)
                    await eventDispatcher.DispatchAsync(new WorkerRunningEvent(this, !messageHandledInPass), cancellationToken: cancellationToken);

                if (!messageHandledInPass)
                {
                    if (sleep <= TimeSpan.Zero)
                        break;

                    await Task.Delay(sleep, cancellationToken);
                }
            }
        }
        finally
        {
            if (eventDispatcher is not null)
                await eventDispatcher.DispatchAsync(new WorkerStoppedEvent(this), cancellationToken: cancellationToken);
        }

        return handledCount;
    }

    private async Task HandleEnvelopeAsync(
        string receiverName,
        IReceiver receiver,
        Envelope envelope,
        CancellationToken cancellationToken)
    {
        var current = envelope.Has<ReceivedStamp>()
            ? envelope
            : envelope.With(new ReceivedStamp(receiverName));

        current = current.With(new ConsumedByWorkerStamp());

        if (eventDispatcher is not null)
        {
            var receivedEvent = new WorkerMessageReceivedEvent(current, receiverName);
            await eventDispatcher.DispatchAsync(receivedEvent, cancellationToken: cancellationToken);
            current = receivedEvent.Envelope;

            if (!receivedEvent.ShouldHandle)
            {
                if (!current.Has<NoAutoAckStamp>())
                    await receiver.AckAsync(current, cancellationToken);
                return;
            }
        }

        try
        {
            var delayStamp = current.Last<DelayStamp>();
            if (delayStamp is not null && delayStamp.Delay > TimeSpan.Zero)
                await Task.Delay(delayStamp.Delay, cancellationToken);

            current = current.WithoutAll<DelayStamp>();
            current = await _bus.DispatchEnvelopeAsync(current, cancellationToken: cancellationToken);

            if (!current.Has<NoAutoAckStamp>())
                await receiver.AckAsync(current, cancellationToken);

            if (eventDispatcher is not null)
                await eventDispatcher.DispatchAsync(new WorkerMessageHandledEvent(current, receiverName), cancellationToken: cancellationToken);
        }
        catch (System.Exception ex) when (ex is not OperationCanceledException)
        {
            var actual = ex is System.Reflection.TargetInvocationException tie && tie.InnerException is not null
                ? tie.InnerException
                : ex;

            var willRetry = retryStrategy is not null && retryStrategy.IsRetryable(current, actual);

            if (eventDispatcher is not null)
            {
                var failedEvent = new WorkerMessageFailedEvent(current, receiverName, actual, willRetry);
                await eventDispatcher.DispatchAsync(failedEvent, cancellationToken: cancellationToken);
                current = failedEvent.Envelope;
                willRetry = failedEvent.WillRetry;
            }

            if (!current.Has<NoAutoAckStamp>())
                await receiver.RejectAsync(current, cancellationToken);

            var errorStamp = ErrorDetailsStamp.FromException(actual);

            if (willRetry && retryStrategy is not null)
            {
                var currentRetries = current.Last<RedeliveryStamp>()?.RetryCount ?? 0;
                var waitTime = retryStrategy.GetWaitingTime(current, actual);
                var retryEnvelope = current
                    .WithoutAll<RedeliveryStamp>()
                    .WithoutAll<ConsumedByWorkerStamp>()
                    .With(
                        new RedeliveryStamp(currentRetries + 1, DateTimeOffset.UtcNow),
                        new DelayStamp(waitTime),
                        errorStamp);

                if (receiver is ISender retrySender)
                    await retrySender.SendAsync(retryEnvelope, cancellationToken);

                if (eventDispatcher is not null)
                    await eventDispatcher.DispatchAsync(new WorkerMessageRetriedEvent(retryEnvelope, receiverName), cancellationToken: cancellationToken);

                return;
            }

            if (failedTransport is not null)
            {
                var failedEnvelope = current
                    .WithoutAll<ConsumedByWorkerStamp>()
                    .With(errorStamp, new SentToFailureTransportStamp(receiverName));

                await failedTransport.SendAsync(failedEnvelope, actual, cancellationToken);
            }
        }
    }
}
