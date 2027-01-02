using Orchestra.Component.Messenger.Exception;
using Orchestra.Contracts.Messenger;
using Orchestra.Contracts.Messenger.Stamp;

namespace Orchestra.Component.Messenger.Retry;

public sealed class MultiplierRetryStrategy : IRetryStrategy
{
    public int MaxRetries { get; }
    public TimeSpan Delay { get; }
    public double Multiplier { get; }
    public TimeSpan? MaxDelay { get; }
    public double Jitter { get; }

    public MultiplierRetryStrategy(
        int maxRetries = 3,
        TimeSpan? delay = null,
        double multiplier = 2.0,
        TimeSpan? maxDelay = null,
        double jitter = 0.0)
    {
        if (maxRetries < 0)
            throw new ArgumentOutOfRangeException(nameof(maxRetries), "MaxRetries cannot be negative.");
        if (delay.HasValue && delay.Value < TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(delay), "Delay cannot be negative.");
        if (multiplier < 1.0)
            throw new ArgumentOutOfRangeException(nameof(multiplier), "Multiplier must be >= 1.0.");
        if (maxDelay.HasValue && maxDelay.Value < TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(maxDelay), "MaxDelay cannot be negative.");

        MaxRetries = maxRetries;
        Delay = delay ?? TimeSpan.FromSeconds(1);
        Multiplier = multiplier;
        MaxDelay = maxDelay;
        Jitter = Math.Clamp(jitter, 0.0, 1.0);
    }

    public bool IsRetryable(Envelope envelope, System.Exception? exception = null)
    {
        ArgumentNullException.ThrowIfNull(envelope);

        if (IsUnrecoverable(exception))
            return false;

        var retries = envelope.Last<RedeliveryStamp>()?.RetryCount ?? 0;
        return retries < MaxRetries;
    }

    public TimeSpan GetWaitingTime(Envelope envelope, System.Exception? exception = null)
    {
        ArgumentNullException.ThrowIfNull(envelope);

        var retries = envelope.Last<RedeliveryStamp>()?.RetryCount ?? 0;
        var baseMs = Delay.TotalMilliseconds * Math.Pow(Multiplier, retries);

        if (double.IsNaN(baseMs) || double.IsInfinity(baseMs))
            baseMs = MaxDelay?.TotalMilliseconds ?? TimeSpan.FromDays(1).TotalMilliseconds;

        if (MaxDelay.HasValue && baseMs > MaxDelay.Value.TotalMilliseconds)
            baseMs = MaxDelay.Value.TotalMilliseconds;

        if (Jitter > 0.0 && baseMs > 0)
        {
            var variance = baseMs * Jitter * ((Random.Shared.NextDouble() * 2.0) - 1.0);
            baseMs = Math.Clamp(baseMs + variance, 0.0, MaxDelay?.TotalMilliseconds ?? double.MaxValue);
        }

        var maxAllowedMs = TimeSpan.MaxValue.TotalMilliseconds - 1.0;
        return TimeSpan.FromMilliseconds(Math.Min(baseMs, maxAllowedMs));
    }

    private static bool IsUnrecoverable(System.Exception? exception)
    {
        while (exception is not null)
        {
            if (exception is IUnrecoverableException)
                return true;

            if (exception is AggregateException agg && agg.InnerExceptions.Any(IsUnrecoverable))
                return true;

            exception = exception.InnerException;
        }

        return false;
    }
}
