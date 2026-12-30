using Orchestra.Component.Mailer.Exception;
using Orchestra.Contracts.Mailer;
using Orchestra.Contracts.Service;

namespace Orchestra.Component.Mailer.Transport;

public abstract class AbstractTransport : ITransport, IResettable
{
    private readonly SemaphoreSlim _rateLock = new(1, 1);
    private readonly TimeProvider _timeProvider;
    private double _maxPerSecond;
    private long _lastSentTicks;

    protected AbstractTransport(TimeProvider? timeProvider = null)
    {
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public double MaxPerSecond
    {
        get => _maxPerSecond;
        set
        {
            if (double.IsNaN(value) || double.IsInfinity(value) || value < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(value), "MaxPerSecond must be a non-negative finite number.");
            }

            _maxPerSecond = value;
        }
    }

    public async Task<SentMessage?> SendAsync(
        Email email,
        Envelope? envelope = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(email);
        cancellationToken.ThrowIfCancellationRequested();

        Envelope resolvedEnvelope;
        try
        {
            resolvedEnvelope = envelope ?? Envelope.Create(email);
        }
        catch (InvalidOperationException ex)
        {
            throw new LogicException(ex.Message, ex);
        }

        if (email.FromAddresses.Count == 0 && email.SenderAddress is null)
        {
            throw new LogicException("An email must have a \"From\" or \"Sender\" address.");
        }

        await EnforceRateLimitAsync(cancellationToken).ConfigureAwait(false);

        var sentMessage = new SentMessage(email, resolvedEnvelope);

        try
        {
            await DoSendAsync(sentMessage, cancellationToken).ConfigureAwait(false);
            return sentMessage;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (MailerException)
        {
            throw;
        }
        catch (System.Exception ex)
        {
            throw new TransportException($"Failed to send email via {GetType().Name}: {ex.Message}", ex, sentMessage.Debug);
        }
    }

    protected abstract Task DoSendAsync(SentMessage message, CancellationToken cancellationToken);

    public virtual void Reset()
    {
        Interlocked.Exchange(ref _lastSentTicks, 0);
    }

    private async Task EnforceRateLimitAsync(CancellationToken cancellationToken)
    {
        if (_maxPerSecond <= 0)
        {
            return;
        }

        await _rateLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var minInterval = TimeSpan.FromSeconds(1.0 / _maxPerSecond);
            var nowTicks = _timeProvider.GetUtcNow().UtcTicks;
            var previousTicks = _lastSentTicks;

            if (previousTicks > 0)
            {
                var elapsed = TimeSpan.FromTicks(nowTicks - previousTicks);
                if (elapsed < minInterval)
                {
                    var delay = minInterval - elapsed;
                    await Task.Delay(delay, _timeProvider, cancellationToken).ConfigureAwait(false);
                    nowTicks = _timeProvider.GetUtcNow().UtcTicks;
                }
            }

            _lastSentTicks = nowTicks;
        }
        finally
        {
            _rateLock.Release();
        }
    }
}
