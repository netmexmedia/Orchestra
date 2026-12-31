using Orchestra.Contracts.Lock.Exception;

namespace Orchestra.Component.Lock.Store;

public sealed class NullStore : IPersistingStore
{
    public Task SaveAsync(Key key, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(key);
        cancellationToken.ThrowIfCancellationRequested();
        return Task.CompletedTask;
    }

    public Task PutOffExpirationAsync(Key key, TimeSpan ttl, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(key);
        cancellationToken.ThrowIfCancellationRequested();

        if (ttl <= TimeSpan.Zero)
        {
            throw new InvalidTtlException("Lock TTL must be greater than TimeSpan.Zero.");
        }

        key.ResetLifetime(ttl);
        return Task.CompletedTask;
    }

    public Task DeleteAsync(Key key, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(key);
        cancellationToken.ThrowIfCancellationRequested();
        return Task.CompletedTask;
    }

    public Task<bool> ExistsAsync(Key key, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(key);
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(false);
    }
}