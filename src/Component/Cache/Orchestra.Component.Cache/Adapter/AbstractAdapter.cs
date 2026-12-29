using Orchestra.Contracts.Cache;
using Orchestra.Contracts.Cache.Exception;
using Orchestra.Contracts.Service;

namespace Orchestra.Component.Cache.Adapter;

public abstract class AbstractAdapter : ICacheItemPool, ICache, IResettable, IDisposable
{
    private readonly Lock _deferredLock = new();
    private readonly Dictionary<string, CacheItem> _deferred = new(StringComparer.Ordinal);
    private readonly StampedeProtector _stampede;
    private bool _disposed;

    protected AbstractAdapter(TimeSpan? defaultLifetime = null, TimeProvider? timeProvider = null)
    {
        if (defaultLifetime.HasValue && defaultLifetime.Value < TimeSpan.Zero)
        {
            throw new InvalidCacheArgumentException("Default lifetime cannot be negative.");
        }

        DefaultLifetime = defaultLifetime;
        TimeProvider = timeProvider ?? TimeProvider.System;
        _stampede = new StampedeProtector(TimeProvider);
    }

    protected TimeSpan? DefaultLifetime { get; }

    protected TimeProvider TimeProvider { get; }

    public ICacheItem GetItem(string key)
    {
        ThrowIfDisposed();
        CacheKeyValidator.ValidateKey(key);

        if (TryGetDeferred(key, out var deferredItem))
        {
            return deferredItem;
        }

        return DoGetItem(key);
    }

    public IReadOnlyDictionary<string, ICacheItem> GetItems(IEnumerable<string> keys)
    {
        ThrowIfDisposed();
        ArgumentNullException.ThrowIfNull(keys);

        var keyList = new List<string>();
        foreach (var key in keys)
        {
            CacheKeyValidator.ValidateKey(key);
            if (!keyList.Contains(key, StringComparer.Ordinal))
            {
                keyList.Add(key);
            }
        }

        if (keyList.Count == 0)
        {
            return new Dictionary<string, ICacheItem>(0);
        }

        var result = new Dictionary<string, ICacheItem>(keyList.Count, StringComparer.Ordinal);
        var remaining = new List<string>(keyList.Count);

        foreach (var key in keyList)
        {
            if (TryGetDeferred(key, out var deferredItem))
            {
                result[key] = deferredItem;
            }
            else
            {
                remaining.Add(key);
            }
        }

        if (remaining.Count > 0)
        {
            foreach (var (key, item) in DoGetItems(remaining))
            {
                result[key] = item;
            }
        }

        return result;
    }

    public bool HasItem(string key)
    {
        ThrowIfDisposed();
        CacheKeyValidator.ValidateKey(key);

        if (TryGetDeferred(key, out _))
        {
            return true;
        }

        return DoHasItem(key);
    }

    public bool Clear()
    {
        ThrowIfDisposed();
        lock (_deferredLock)
        {
            _deferred.Clear();
        }

        return DoClear();
    }

    public bool DeleteItem(string key)
    {
        ThrowIfDisposed();
        CacheKeyValidator.ValidateKey(key);

        lock (_deferredLock)
        {
            _deferred.Remove(key);
        }

        return DoDeleteItem(key);
    }

    public bool DeleteItems(IEnumerable<string> keys)
    {
        ThrowIfDisposed();
        ArgumentNullException.ThrowIfNull(keys);

        var keyList = new List<string>();
        foreach (var key in keys)
        {
            CacheKeyValidator.ValidateKey(key);
            keyList.Add(key);
        }

        if (keyList.Count == 0)
        {
            return true;
        }

        lock (_deferredLock)
        {
            foreach (var key in keyList)
            {
                _deferred.Remove(key);
            }
        }

        return DoDeleteItems(keyList);
    }

    public bool Save(ICacheItem item)
    {
        ThrowIfDisposed();
        ArgumentNullException.ThrowIfNull(item);

        if (item is not CacheItem concrete)
        {
            throw new InvalidCacheArgumentException(
                $"Cache items must be created by the cache pool (expected {nameof(CacheItem)}, got {item.GetType().Name}).");
        }

        ApplyDefaultLifetimeIfUnset(concrete);

        lock (_deferredLock)
        {
            _deferred.Remove(concrete.Key);
        }

        return DoSave(concrete);
    }

    public bool SaveDeferred(ICacheItem item)
    {
        ThrowIfDisposed();
        ArgumentNullException.ThrowIfNull(item);

        if (item is not CacheItem concrete)
        {
            throw new InvalidCacheArgumentException(
                $"Cache items must be created by the cache pool (expected {nameof(CacheItem)}, got {item.GetType().Name}).");
        }

        ApplyDefaultLifetimeIfUnset(concrete);

        lock (_deferredLock)
        {
            _deferred[concrete.Key] = concrete;
        }

        return true;
    }

    public bool Commit()
    {
        ThrowIfDisposed();
        List<CacheItem> batch;
        lock (_deferredLock)
        {
            if (_deferred.Count == 0)
            {
                return true;
            }

            batch = new List<CacheItem>(_deferred.Values);
            _deferred.Clear();
        }

        var allSucceeded = true;
        foreach (var item in batch)
        {
            if (!DoSave(item))
            {
                allSucceeded = false;
            }
        }

        return allSucceeded;
    }

    public T Get<T>(string key, Func<ICacheItem, T> callback, double? beta = null)
    {
        ThrowIfDisposed();
        return _stampede.Get(this, key, callback, beta, DefaultLifetime);
    }

    public Task<T> GetAsync<T>(
        string key,
        Func<ICacheItem, CancellationToken, Task<T>> callback,
        double? beta = null,
        CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();
        return _stampede.GetAsync(this, key, callback, beta, DefaultLifetime, cancellationToken);
    }

    public bool Delete(string key) => DeleteItem(key);

    public Task<bool> DeleteAsync(string key, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(DeleteItem(key));
    }

    public virtual void Reset()
    {
        ThrowIfDisposed();
        Commit();
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        try
        {
            Commit();
        }
        catch
        {
            // Suppress commit errors during disposal
        }

        Dispose(true);
        _disposed = true;
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
    }

    protected void ThrowIfDisposed()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
    }

    protected bool IsExpired(DateTimeOffset? expiry) =>
        expiry.HasValue && expiry.Value <= TimeProvider.GetUtcNow();

    private void ApplyDefaultLifetimeIfUnset(CacheItem item)
    {
        if (!item.HasExplicitExpiry && DefaultLifetime.HasValue)
        {
            item.ExpiresAfter(DefaultLifetime.Value);
        }
    }

    private bool TryGetDeferred(string key, out CacheItem item)
    {
        lock (_deferredLock)
        {
            if (_deferred.TryGetValue(key, out var found))
            {
                if (IsExpired(found.Expiry))
                {
                    _deferred.Remove(key);
                    item = null!;
                    return false;
                }

                item = CacheItem.CreateHit(
                    found.Key,
                    found.RawValue,
                    found.Expiry,
                    found.Metadata,
                    TimeProvider);
                return true;
            }
        }

        item = null!;
        return false;
    }

    protected abstract CacheItem DoGetItem(string key);

    protected virtual IReadOnlyDictionary<string, ICacheItem> DoGetItems(IReadOnlyList<string> keys)
    {
        var result = new Dictionary<string, ICacheItem>(keys.Count, StringComparer.Ordinal);
        foreach (var key in keys)
        {
            result[key] = DoGetItem(key);
        }

        return result;
    }

    protected abstract bool DoHasItem(string key);

    protected abstract bool DoClear();

    protected abstract bool DoDeleteItem(string key);

    protected virtual bool DoDeleteItems(IReadOnlyList<string> keys)
    {
        var allSucceeded = true;
        foreach (var key in keys)
        {
            if (!DoDeleteItem(key))
            {
                allSucceeded = false;
            }
        }

        return allSucceeded;
    }

    protected abstract bool DoSave(CacheItem item);
}
