using Orchestra.Contracts.Lock.Exception;

namespace Orchestra.Component.Lock.Store;

public sealed class RetryTillSaveStore : IBlockingStore
{
    private readonly IPersistingStore _inner;
    private readonly TimeSpan _retrySleep;
    private readonly int _maxRetries;

    public RetryTillSaveStore(
        IPersistingStore inner,
        TimeSpan? retrySleep = null,
        int maxRetries = LockConstants.DefaultMaxRetries)
    {
        ArgumentNullException.ThrowIfNull(inner);

        var effectiveSleep = retrySleep ?? TimeSpan.FromMilliseconds(LockConstants.DefaultRetrySleepMilliseconds);
        if (effectiveSleep <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(retrySleep), "Retry sleep duration must be greater than TimeSpan.Zero.");
        }

        if (maxRetries < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maxRetries), "Max retries cannot be negative.");
        }

        _inner = inner;
        _retrySleep = effectiveSleep;
        _maxRetries = maxRetries;
    }

    public Task SaveAsync(Key key, CancellationToken cancellationToken = default)
        => _inner.SaveAsync(key, cancellationToken);

    public async Task WaitAndSaveAsync(Key key, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(key);

        var attempts = 0;
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                await _inner.SaveAsync(key, cancellationToken).ConfigureAwait(false);
                return;
            }
            catch (LockConflictedException) when (attempts < _maxRetries)
            {
                attempts++;
                // Add +/- 10% jitter to avoid thundering-herd lock contention.
                var jitterFactor = 0.9 + (Random.Shared.NextDouble() * 0.2);
                var delay = TimeSpan.FromTicks((long)(_retrySleep.Ticks * jitterFactor));
                await Task.Delay(delay, cancellationToken).ConfigureAwait(false);
            }
        }
    }

    public Task PutOffExpirationAsync(Key key, TimeSpan ttl, CancellationToken cancellationToken = default)
        => _inner.PutOffExpirationAsync(key, ttl, cancellationToken);

    public Task DeleteAsync(Key key, CancellationToken cancellationToken = default)
        => _inner.DeleteAsync(key, cancellationToken);

    public Task<bool> ExistsAsync(Key key, CancellationToken cancellationToken = default)
        => _inner.ExistsAsync(key, cancellationToken);
}
