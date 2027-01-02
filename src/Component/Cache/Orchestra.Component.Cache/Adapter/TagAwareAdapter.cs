using System.Text.Json;
using Orchestra.Contracts.Cache;
using Orchestra.Contracts.Service;

namespace Orchestra.Component.Cache.Adapter;

public sealed class TagAwareAdapter : ITagAwareCacheItemPool, ITagAwareCache, IPrunableCache, IResettable, IDisposable
{
    private const string TagVersionPrefix = "__orchestra_tag_ver__";
    private const string TagSnapshotMetadataKey = "__orchestra_tag_versions__";

    private readonly ICacheItemPool _itemsPool;
    private readonly ICacheItemPool _tagsPool;
    private readonly StampedeProtector _stampede;
    private readonly Lock _tagLock = new();
    private bool _disposed;

    public TagAwareAdapter(
        ICacheItemPool itemsPool,
        ICacheItemPool? tagsPool = null,
        TimeProvider? timeProvider = null)
    {
        ArgumentNullException.ThrowIfNull(itemsPool);
        _itemsPool = itemsPool;
        _tagsPool = tagsPool ?? itemsPool;
        _stampede = new StampedeProtector(timeProvider);
    }

    public ICacheItem GetItem(string key)
    {
        ThrowIfDisposed();
        CacheKeyValidator.ValidateKey(key);

        var item = _itemsPool.GetItem(key);
        if (!item.IsHit)
        {
            return item;
        }

        if (!AreTagVersionsCurrent(item))
        {
            _itemsPool.DeleteItem(key);
            return CacheItem.CreateMiss(key);
        }

        return item;
    }

    public IReadOnlyDictionary<string, ICacheItem> GetItems(IEnumerable<string> keys)
    {
        ThrowIfDisposed();
        ArgumentNullException.ThrowIfNull(keys);

        var rawItems = _itemsPool.GetItems(keys);
        var result = new Dictionary<string, ICacheItem>(rawItems.Count, StringComparer.Ordinal);
        var staleKeys = new List<string>();

        foreach (var (key, item) in rawItems)
        {
            if (item.IsHit && !AreTagVersionsCurrent(item))
            {
                staleKeys.Add(key);
                result[key] = CacheItem.CreateMiss(key);
            }
            else
            {
                result[key] = item;
            }
        }

        if (staleKeys.Count > 0)
        {
            _itemsPool.DeleteItems(staleKeys);
        }

        return result;
    }

    public bool HasItem(string key) => GetItem(key).IsHit;

    public bool Clear()
    {
        ThrowIfDisposed();
        var itemsCleared = _itemsPool.Clear();
        var tagsCleared = ReferenceEquals(_itemsPool, _tagsPool) || _tagsPool.Clear();
        return itemsCleared && tagsCleared;
    }

    public bool DeleteItem(string key)
    {
        ThrowIfDisposed();
        return _itemsPool.DeleteItem(key);
    }

    public bool DeleteItems(IEnumerable<string> keys)
    {
        ThrowIfDisposed();
        return _itemsPool.DeleteItems(keys);
    }

    public bool Save(ICacheItem item)
    {
        ThrowIfDisposed();
        ArgumentNullException.ThrowIfNull(item);

        AttachTagVersions(item);
        return _itemsPool.Save(item);
    }

    public bool SaveDeferred(ICacheItem item)
    {
        ThrowIfDisposed();
        ArgumentNullException.ThrowIfNull(item);

        AttachTagVersions(item);
        return _itemsPool.SaveDeferred(item);
    }

    public bool Commit()
    {
        ThrowIfDisposed();
        return _itemsPool.Commit();
    }

    public bool InvalidateTags(params string[] tags) => InvalidateTags((IEnumerable<string>)tags);

    public bool InvalidateTags(IEnumerable<string> tags)
    {
        ThrowIfDisposed();
        ArgumentNullException.ThrowIfNull(tags);

        var validatedTags = new List<string>();
        foreach (var tag in tags)
        {
            CacheKeyValidator.ValidateTag(tag);
            if (!validatedTags.Contains(tag, StringComparer.Ordinal))
            {
                validatedTags.Add(tag);
            }
        }

        if (validatedTags.Count == 0)
        {
            return true;
        }

        lock (_tagLock)
        {
            var allSucceeded = true;
            foreach (var tag in validatedTags)
            {
                var versionKey = GetTagVersionKey(tag);
                var versionItem = _tagsPool.GetItem(versionKey);
                var currentVersion = versionItem.IsHit ? ExtractLong(versionItem.Get()) : 0L;
                versionItem.Set(currentVersion + 1L);
                versionItem.ExpiresAt(null);

                if (!_tagsPool.Save(versionItem))
                {
                    allSucceeded = false;
                }
            }

            return allSucceeded;
        }
    }

    public T Get<T>(string key, Func<ICacheItem, T> callback, double? beta = null)
    {
        ThrowIfDisposed();
        return _stampede.Get(this, key, callback, beta, defaultLifetime: null);
    }

    public Task<T> GetAsync<T>(
        string key,
        Func<ICacheItem, CancellationToken, Task<T>> callback,
        double? beta = null,
        CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();
        return _stampede.GetAsync(this, key, callback, beta, defaultLifetime: null, cancellationToken);
    }

    public bool Delete(string key) => DeleteItem(key);

    public Task<bool> DeleteAsync(string key, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(DeleteItem(key));
    }

    public Task<bool> InvalidateTagsAsync(IEnumerable<string> tags, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(InvalidateTags(tags));
    }

    public bool Prune()
    {
        ThrowIfDisposed();
        var ok1 = _itemsPool is not IPrunableCache p1 || p1.Prune();
        var ok2 = ReferenceEquals(_itemsPool, _tagsPool) || _tagsPool is not IPrunableCache p2 || p2.Prune();
        return ok1 && ok2;
    }

    public void Reset()
    {
        ThrowIfDisposed();
        if (_itemsPool is IResettable r1)
        {
            r1.Reset();
        }

        if (!ReferenceEquals(_itemsPool, _tagsPool) && _tagsPool is IResettable r2)
        {
            r2.Reset();
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        if (_itemsPool is IDisposable d1)
        {
            d1.Dispose();
        }

        if (!ReferenceEquals(_itemsPool, _tagsPool) && _tagsPool is IDisposable d2)
        {
            d2.Dispose();
        }

        _disposed = true;
    }

    private void AttachTagVersions(ICacheItem item)
    {
        if (item is not CacheItem concrete)
        {
            return;
        }

        var tags = concrete.GetTags();
        if (tags.Count == 0)
        {
            return;
        }

        lock (_tagLock)
        {
            var versions = new Dictionary<string, long>(tags.Count, StringComparer.Ordinal);
            foreach (var tag in tags)
            {
                versions[tag] = GetOrInitializeTagVersion(tag);
            }

            var meta = new Dictionary<string, object?>(concrete.Metadata, StringComparer.Ordinal)
            {
                [CacheMetadataKeys.Tags] = tags.ToArray(),
                [TagSnapshotMetadataKey] = versions
            };
            concrete.Metadata = meta;
        }
    }

    private bool AreTagVersionsCurrent(ICacheItem item)
    {
        if (item is not CacheItem concrete)
        {
            return true;
        }

        if (!concrete.Metadata.TryGetValue(TagSnapshotMetadataKey, out var rawVersions) ||
            rawVersions is null)
        {
            return true;
        }

        var snapshot = ParseTagVersionSnapshot(rawVersions);
        if (snapshot.Count == 0)
        {
            return true;
        }

        lock (_tagLock)
        {
            foreach (var (tag, expectedVersion) in snapshot)
            {
                var currentVersion = GetCurrentTagVersion(tag);
                if (currentVersion != expectedVersion)
                {
                    return false;
                }
            }

            return true;
        }
    }

    private long GetOrInitializeTagVersion(string tag)
    {
        var versionKey = GetTagVersionKey(tag);
        var versionItem = _tagsPool.GetItem(versionKey);
        if (versionItem.IsHit)
        {
            return ExtractLong(versionItem.Get());
        }

        const long initialVersion = 1L;
        versionItem.Set(initialVersion);
        versionItem.ExpiresAt(null);
        _tagsPool.Save(versionItem);
        return initialVersion;
    }

    private long GetCurrentTagVersion(string tag)
    {
        var versionKey = GetTagVersionKey(tag);
        var versionItem = _tagsPool.GetItem(versionKey);
        return versionItem.IsHit ? ExtractLong(versionItem.Get()) : 0L;
    }

    private static string GetTagVersionKey(string tag) => $"{TagVersionPrefix}{tag}";

    private static long ExtractLong(object? value) => value switch
    {
        long l => l,
        int i => i,
        JsonElement je when je.ValueKind == JsonValueKind.Number => je.GetInt64(),
        _ => 0L
    };

    private static Dictionary<string, long> ParseTagVersionSnapshot(object rawVersions)
    {
        var result = new Dictionary<string, long>(StringComparer.Ordinal);
        if (rawVersions is IReadOnlyDictionary<string, long> dict)
        {
            foreach (var (k, v) in dict)
            {
                result[k] = v;
            }

            return result;
        }

        if (rawVersions is JsonElement je && je.ValueKind == JsonValueKind.Object)
        {
            foreach (var prop in je.EnumerateObject())
            {
                if (prop.Value.ValueKind == JsonValueKind.Number)
                {
                    result[prop.Name] = prop.Value.GetInt64();
                }
            }
        }

        return result;
    }

    private void ThrowIfDisposed()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
    }
}
