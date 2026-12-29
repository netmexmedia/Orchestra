namespace Orchestra.Contracts.Cache;

public interface ICacheItemPool
{
    ICacheItem GetItem(string key);

    IReadOnlyDictionary<string, ICacheItem> GetItems(IEnumerable<string> keys);

    bool HasItem(string key);

    bool Clear();

    bool DeleteItem(string key);

    bool DeleteItems(IEnumerable<string> keys);

    bool Save(ICacheItem item);

    bool SaveDeferred(ICacheItem item);

    bool Commit();

    Task<ICacheItem> GetItemAsync(string key, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(GetItem(key));
    }

    Task<IReadOnlyDictionary<string, ICacheItem>> GetItemsAsync(
        IEnumerable<string> keys,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(GetItems(keys));
    }

    Task<bool> HasItemAsync(string key, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(HasItem(key));
    }

    Task<bool> ClearAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Clear());
    }

    Task<bool> DeleteItemAsync(string key, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(DeleteItem(key));
    }

    Task<bool> DeleteItemsAsync(IEnumerable<string> keys, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(DeleteItems(keys));
    }

    Task<bool> SaveAsync(ICacheItem item, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Save(item));
    }

    Task<bool> SaveDeferredAsync(ICacheItem item, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(SaveDeferred(item));
    }

    Task<bool> CommitAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Commit());
    }
}
