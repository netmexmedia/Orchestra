namespace Orchestra.Component.Lock.Store;

public interface IPersistingStore
{
    Task SaveAsync(Key key, CancellationToken cancellationToken = default);

    Task PutOffExpirationAsync(Key key, TimeSpan ttl, CancellationToken cancellationToken = default);

    Task DeleteAsync(Key key, CancellationToken cancellationToken = default);

    Task<bool> ExistsAsync(Key key, CancellationToken cancellationToken = default);
}