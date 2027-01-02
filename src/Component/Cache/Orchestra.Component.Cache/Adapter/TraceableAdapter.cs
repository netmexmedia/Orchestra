using System.Diagnostics;
using Orchestra.Contracts.Cache;
using Orchestra.Contracts.Cache.Exception;
using Orchestra.Contracts.Service;

namespace Orchestra.Component.Cache.Adapter;

public sealed class TraceableAdapter : ITagAwareCacheItemPool, ITagAwareCache, IPrunableCache, IResettable, IDisposable
{
    private readonly ICacheItemPool _inner;
    private readonly Lock _lock = new();
    private readonly List<CacheTraceEntry> _calls = [];
    private int _hits;
    private int _misses;
    private bool _disposed;

    public TraceableAdapter(ICacheItemPool inner)
    {
        ArgumentNullException.ThrowIfNull(inner);
        _inner = inner;
    }

    public ICacheItemPool InnerPool => _inner;

    public IReadOnlyList<CacheTraceEntry> Calls
    {
        get
        {
            lock (_lock)
            {
                return _calls.ToArray();
            }
        }
    }

    public int Hits
    {
        get
        {
            lock (_lock)
            {
                return _hits;
            }
        }
    }

    public int Misses
    {
        get
        {
            lock (_lock)
            {
                return _misses;
            }
        }
    }

    public ICacheItem GetItem(string key)
    {
        ThrowIfDisposed();
        var start = Stopwatch.GetTimestamp();
        var item = _inner.GetItem(key);
        var elapsed = Stopwatch.GetElapsedTime(start);

        var hit = item.IsHit ? 1 : 0;
        var miss = item.IsHit ? 0 : 1;
        Record("getItem", [key], hit, miss, elapsed);
        return item;
    }

    public IReadOnlyDictionary<string, ICacheItem> GetItems(IEnumerable<string> keys)
    {
        ThrowIfDisposed();
        var keyList = keys as IReadOnlyList<string> ?? keys.ToList();
        var start = Stopwatch.GetTimestamp();
        var items = _inner.GetItems(keyList);
        var elapsed = Stopwatch.GetElapsedTime(start);

        var hits = items.Values.Count(static i => i.IsHit);
        var misses = items.Count - hits;
        Record("getItems", keyList, hits, misses, elapsed);
        return items;
    }

    public bool HasItem(string key)
    {
        ThrowIfDisposed();
        var start = Stopwatch.GetTimestamp();
        var exists = _inner.HasItem(key);
        var elapsed = Stopwatch.GetElapsedTime(start);

        Record("hasItem", [key], exists ? 1 : 0, exists ? 0 : 1, elapsed);
        return exists;
    }

    public bool Clear()
    {
        ThrowIfDisposed();
        var start = Stopwatch.GetTimestamp();
        var result = _inner.Clear();
        Record("clear", Array.Empty<string>(), 0, 0, Stopwatch.GetElapsedTime(start));
        return result;
    }

    public bool DeleteItem(string key)
    {
        ThrowIfDisposed();
        var start = Stopwatch.GetTimestamp();
        var result = _inner.DeleteItem(key);
        Record("deleteItem", [key], 0, 0, Stopwatch.GetElapsedTime(start));
        return result;
    }

    public bool DeleteItems(IEnumerable<string> keys)
    {
        ThrowIfDisposed();
        var keyList = keys as IReadOnlyList<string> ?? keys.ToList();
        var start = Stopwatch.GetTimestamp();
        var result = _inner.DeleteItems(keyList);
        Record("deleteItems", keyList, 0, 0, Stopwatch.GetElapsedTime(start));
        return result;
    }

    public bool Save(ICacheItem item)
    {
        ThrowIfDisposed();
        ArgumentNullException.ThrowIfNull(item);
        var start = Stopwatch.GetTimestamp();
        var result = _inner.Save(item);
        Record("save", [item.Key], 0, 0, Stopwatch.GetElapsedTime(start));
        return result;
    }

    public bool SaveDeferred(ICacheItem item)
    {
        ThrowIfDisposed();
        ArgumentNullException.ThrowIfNull(item);
        var start = Stopwatch.GetTimestamp();
        var result = _inner.SaveDeferred(item);
        Record("saveDeferred", [item.Key], 0, 0, Stopwatch.GetElapsedTime(start));
        return result;
    }

    public bool Commit()
    {
        ThrowIfDisposed();
        var start = Stopwatch.GetTimestamp();
        var result = _inner.Commit();
        Record("commit", Array.Empty<string>(), 0, 0, Stopwatch.GetElapsedTime(start));
        return result;
    }

    public bool InvalidateTags(params string[] tags) => InvalidateTags((IEnumerable<string>)tags);

    public bool InvalidateTags(IEnumerable<string> tags)
    {
        ThrowIfDisposed();
        if (_inner is not ITagAwareCacheItemPool tagPool)
        {
            throw new CacheException($"Wrapped pool \"{_inner.GetType().Name}\" does not support tag invalidation.");
        }

        var tagList = tags as IReadOnlyList<string> ?? tags.ToList();
        var start = Stopwatch.GetTimestamp();
        var result = tagPool.InvalidateTags(tagList);
        Record("invalidateTags", tagList, 0, 0, Stopwatch.GetElapsedTime(start));
        return result;
    }

    public Task<bool> InvalidateTagsAsync(IEnumerable<string> tags, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(InvalidateTags(tags));
    }

    public T Get<T>(string key, Func<ICacheItem, T> callback, double? beta = null)
    {
        ThrowIfDisposed();
        if (_inner is ICache cache)
        {
            var start = Stopwatch.GetTimestamp();
            var computed = false;
            var result = cache.Get(key, item =>
            {
                computed = true;
                return callback(item);
            }, beta);
            Record("get", [key], computed ? 0 : 1, computed ? 1 : 0, Stopwatch.GetElapsedTime(start));
            return result;
        }

        throw new CacheException($"Wrapped pool \"{_inner.GetType().Name}\" does not implement {nameof(ICache)}.");
    }

    public async Task<T> GetAsync<T>(
        string key,
        Func<ICacheItem, CancellationToken, Task<T>> callback,
        double? beta = null,
        CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();
        if (_inner is ICache cache)
        {
            var start = Stopwatch.GetTimestamp();
            var computed = false;
            var result = await cache.GetAsync(key, async (item, ct) =>
            {
                computed = true;
                return await callback(item, ct).ConfigureAwait(false);
            }, beta, cancellationToken).ConfigureAwait(false);
            Record("getAsync", [key], computed ? 0 : 1, computed ? 1 : 0, Stopwatch.GetElapsedTime(start));
            return result;
        }

        throw new CacheException($"Wrapped pool \"{_inner.GetType().Name}\" does not implement {nameof(ICache)}.");
    }

    public bool Delete(string key) => DeleteItem(key);

    public Task<bool> DeleteAsync(string key, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(DeleteItem(key));
    }

    public bool Prune()
    {
        ThrowIfDisposed();
        return _inner is not IPrunableCache prunable || prunable.Prune();
    }

    public void Reset()
    {
        ThrowIfDisposed();
        lock (_lock)
        {
            _calls.Clear();
            _hits = 0;
            _misses = 0;
        }

        if (_inner is IResettable resettable)
        {
            resettable.Reset();
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        if (_inner is IDisposable disposable)
        {
            disposable.Dispose();
        }

        _disposed = true;
    }

    private void Record(string operation, IReadOnlyList<string> keys, int hits, int misses, TimeSpan duration)
    {
        lock (_lock)
        {
            _hits += hits;
            _misses += misses;
            _calls.Add(new CacheTraceEntry(operation, keys, hits, misses, duration));
        }
    }

    private void ThrowIfDisposed()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
    }
}
