namespace Orchestra.Contracts.Cache;

public interface ICache
{
    T Get<T>(string key, Func<ICacheItem, T> callback, double? beta = null);

    Task<T> GetAsync<T>(
        string key,
        Func<ICacheItem, CancellationToken, Task<T>> callback,
        double? beta = null,
        CancellationToken cancellationToken = default);

    bool Delete(string key);

    Task<bool> DeleteAsync(string key, CancellationToken cancellationToken = default);
}