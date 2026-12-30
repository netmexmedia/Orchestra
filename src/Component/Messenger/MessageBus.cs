using System.Threading.Channels;
using Orchestra.Component.Messenger.Exception;
using Orchestra.Component.Messenger.Handler;
using Orchestra.Component.Messenger.Middleware;
using Orchestra.Component.Messenger.Transport;
using Orchestra.Contracts.Messenger;
using Orchestra.Contracts.Messenger.Stamp;

namespace Orchestra.Component.Messenger;

public class MessageBus(
    IEnumerable<IMiddleware>? middlewares = null,
    IRetryStrategy? retryStrategy = null,
    IFailedMessageTransport? failedTransport = null) : IMessageBus
{
    private readonly Lock _lock = new();
    private readonly Dictionary<Type, List<RegisteredHandler>> _handlers = new();
    private readonly List<IMiddleware> _middlewares = middlewares?.ToList() ?? [];
    private readonly Channel<Envelope> _asyncQueue = Channel.CreateUnbounded<Envelope>();

    public int PendingCount => _asyncQueue.Reader.Count;
    public IFailedMessageTransport? FailedTransport => failedTransport;

    public void AddMiddleware(IMiddleware middleware)
    {
        ArgumentNullException.ThrowIfNull(middleware);
        lock (_lock)
            _middlewares.Add(middleware);
    }

    public void AddHandler(RegisteredHandler handler)
    {
        ArgumentNullException.ThrowIfNull(handler);

        lock (_lock)
        {
            if (!_handlers.TryGetValue(handler.MessageType, out var list))
            {
                list = [];
                _handlers[handler.MessageType] = list;
            }

            list.Add(handler);
            _handlers[handler.MessageType] = list.OrderByDescending(h => h.Priority).ToList();
        }
    }

    public async Task DispatchAsync<TMessage>(TMessage message, CancellationToken cancellationToken = default)
        where TMessage : class
    {
        await DispatchEnvelopeAsync(message, stamps: null, cancellationToken);
    }

    public async Task<Envelope> DispatchEnvelopeAsync(
        object message,
        IEnumerable<IStamp>? stamps = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);

        var envelope = new Envelope(message, stamps);
        var messageType = envelope.Message.GetType();

        List<RegisteredHandler> handlersSnapshot;
        List<IMiddleware> middlewaresSnapshot;
        lock (_lock)
        {
            handlersSnapshot = ResolveMatchingHandlers(messageType, envelope);
            middlewaresSnapshot = [.. _middlewares];
        }

        if (handlersSnapshot.Count == 0 && !HasHandlingMiddleware(middlewaresSnapshot))
            throw new NoHandlerForMessageException(messageType);

        var deferMiddleware = middlewaresSnapshot.OfType<DispatchAfterCurrentBusMiddleware>().FirstOrDefault();
        if (deferMiddleware is not null && deferMiddleware.TryDefer(envelope, this))
            return envelope;

        MiddlewareNext terminal = async (env, ct) =>
        {
            var current = env;
            var hasAsync = false;
            var exceptions = new List<System.Exception>();

            foreach (var handler in handlersSnapshot)
            {
                ct.ThrowIfCancellationRequested();

                if (handler.IsAsync)
                {
                    hasAsync = true;
                    continue;
                }

                try
                {
                    var result = await handler.InvokeAsync(current.Message, ct);
                    current = current.With(new HandledStamp(result, handler.EffectiveName));
                }
                catch (System.Exception ex) when (ex is not OperationCanceledException)
                {
                    var actual = UnwrapException(ex);
                    exceptions.Add(actual);
                }
            }

            if (exceptions.Count > 0)
                throw new HandlerFailedException(current, exceptions);

            if (hasAsync)
            {
                var queuedEnvelope = current.With(new SentStamp("async"));
                await _asyncQueue.Writer.WriteAsync(queuedEnvelope, ct);
                current = queuedEnvelope;
            }

            return current;
        };

        var pipeline = BuildMiddlewarePipeline(middlewaresSnapshot, terminal);
        return await pipeline(envelope, cancellationToken);
    }

    public async Task<int> ConsumeAsync(int? maxMessages = null, CancellationToken cancellationToken = default)
    {
        var processed = 0;

        while (await _asyncQueue.Reader.WaitToReadAsync(cancellationToken))
        {
            while (_asyncQueue.Reader.TryRead(out var envelope))
            {
                await ProcessQueuedEnvelopeAsync(envelope, cancellationToken);

                processed++;
                if (maxMessages.HasValue && processed >= maxMessages.Value)
                    return processed;
            }
        }

        return processed;
    }

    public async Task<int> DrainAsync(CancellationToken cancellationToken = default)
    {
        var processed = 0;

        while (_asyncQueue.Reader.TryRead(out var envelope))
        {
            cancellationToken.ThrowIfCancellationRequested();
            await ProcessQueuedEnvelopeAsync(envelope, cancellationToken);
            processed++;
        }

        return processed;
    }

    public async Task<bool> RetryFailedAsync(string id, CancellationToken cancellationToken = default)
    {
        if (failedTransport is null)
            return false;

        var entry = await failedTransport.FindAsync(id, cancellationToken);
        if (entry is null)
            return false;

        var cleanEnvelope = entry.Envelope
            .WithoutAll<ErrorDetailsStamp>()
            .WithoutAll<RedeliveryStamp>()
            .WithoutAll<DelayStamp>()
            .WithoutAll<SentToFailureTransportStamp>();

        await DispatchEnvelopeAsync(cleanEnvelope, cancellationToken: cancellationToken);
        await failedTransport.RemoveAsync(id, cancellationToken);
        return true;
    }

    private List<RegisteredHandler> ResolveMatchingHandlers(Type messageType, Envelope envelope)
    {
        var busName = envelope.Last<BusNameStamp>()?.BusName;
        var receivedFrom = envelope.Last<ReceivedStamp>()?.TransportName;
        var matched = new List<RegisteredHandler>();

        foreach (var (registeredType, list) in _handlers)
        {
            if (registeredType == messageType || registeredType.IsAssignableFrom(messageType))
                matched.AddRange(list);
        }

        return matched
            .Where(h => h.Bus is null || string.Equals(h.Bus, busName, StringComparison.Ordinal))
            .Where(h => h.FromTransport is null || string.Equals(h.FromTransport, receivedFrom, StringComparison.Ordinal))
            .OrderByDescending(h => h.Priority)
            .ToList();
    }

    private static bool HasHandlingMiddleware(List<IMiddleware> middlewares)
        => middlewares.Any(m => m is HandleMessageMiddleware or SendMessageMiddleware);

    private static MiddlewareNext BuildMiddlewarePipeline(List<IMiddleware> middlewares, MiddlewareNext terminal)
    {
        var next = terminal;
        for (var i = middlewares.Count - 1; i >= 0; i--)
        {
            var currentMiddleware = middlewares[i];
            var capturedNext = next;
            next = (env, ct) => currentMiddleware.HandleAsync(env, capturedNext, ct);
        }
        return next;
    }

    private async Task ProcessQueuedEnvelopeAsync(Envelope envelope, CancellationToken cancellationToken)
    {
        var delayStamp = envelope.Last<DelayStamp>();
        if (delayStamp is not null && delayStamp.Delay > TimeSpan.Zero)
            await Task.Delay(delayStamp.Delay, cancellationToken);

        var receivedEnvelope = envelope.WithoutAll<DelayStamp>().With(new ReceivedStamp("async"));

        List<RegisteredHandler> asyncHandlers;
        lock (_lock)
        {
            asyncHandlers = ResolveMatchingHandlers(receivedEnvelope.Message.GetType(), receivedEnvelope)
                .Where(h => h.IsAsync)
                .ToList();
        }

        try
        {
            foreach (var handler in asyncHandlers)
            {
                cancellationToken.ThrowIfCancellationRequested();
                await handler.InvokeAsync(receivedEnvelope.Message, cancellationToken);
            }
        }
        catch (System.Exception ex) when (ex is not OperationCanceledException)
        {
            var actualEx = UnwrapException(ex);
            var errorStamp = ErrorDetailsStamp.FromException(actualEx);

            if (retryStrategy is not null && retryStrategy.IsRetryable(receivedEnvelope, actualEx))
            {
                var currentRetries = receivedEnvelope.Last<RedeliveryStamp>()?.RetryCount ?? 0;
                var waitTime = retryStrategy.GetWaitingTime(receivedEnvelope, actualEx);

                var retryEnvelope = receivedEnvelope
                    .WithoutAll<RedeliveryStamp>()
                    .With(
                        new RedeliveryStamp(currentRetries + 1, DateTimeOffset.UtcNow),
                        new DelayStamp(waitTime),
                        errorStamp);

                await _asyncQueue.Writer.WriteAsync(retryEnvelope, cancellationToken);
                return;
            }

            if (failedTransport is not null)
            {
                await failedTransport.SendAsync(
                    receivedEnvelope.With(errorStamp, new SentToFailureTransportStamp("async")),
                    actualEx,
                    cancellationToken);
                return;
            }

            throw;
        }
    }

    private static System.Exception UnwrapException(System.Exception ex)
        => ex is System.Reflection.TargetInvocationException tie && tie.InnerException is not null
            ? tie.InnerException
            : ex;
}
