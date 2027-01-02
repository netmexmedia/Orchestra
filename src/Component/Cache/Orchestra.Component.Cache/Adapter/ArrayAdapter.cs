using Orchestra.Component.Cache.Marshaller;
using Orchestra.Contracts.Cache.Exception;

namespace Orchestra.Component.Cache.Adapter;

public sealed class ArrayAdapter : AbstractAdapter
{
    private sealed record StoredEntry(
        object? Value,
        byte[]? SerializedPayload,
        DateTimeOffset? Expiry,
        IReadOnlyDictionary<string, object?> Metadata);

    private readonly Lock _lock = new();
    private readonly Dictionary<string, LinkedListNode<(string Key, StoredEntry Entry)>> _entries =
        new(StringComparer.Ordinal);
    private readonly LinkedList<(string Key, StoredEntry Entry)> _lruOrder = new();
    private readonly bool _storeSerialized;
    private readonly int _maxItems;
    private readonly ICacheMarshaller _marshaller;

    public ArrayAdapter(
        TimeSpan? defaultLifetime = null,
        bool storeSerialized = true,
        int maxItems = 0,
        TimeProvider? timeProvider = null,
        ICacheMarshaller? marshaller = null)
        : base(defaultLifetime, timeProvider)
    {
        if (maxItems < 0)
        {
            throw new InvalidCacheArgumentException("maxItems must be >= 0 (0 means unbounded).");
        }

        _storeSerialized = storeSerialized;
        _maxItems = maxItems;
        _marshaller = marshaller ?? JsonCacheMarshaller.Default;
    }

    public IReadOnlyDictionary<string, object?> GetValues()
    {
        ThrowIfDisposed();
        lock (_lock)
        {
            var result = new Dictionary<string, object?>(_entries.Count, StringComparer.Ordinal);
            var expiredKeys = new List<string>();

            foreach (var (key, node) in _entries)
            {
                if (IsExpired(node.Value.Entry.Expiry))
                {
                    expiredKeys.Add(key);
                    continue;
                }

                result[key] = ExtractValue(node.Value.Entry);
            }

            foreach (var key in expiredKeys)
            {
                RemoveNode(key);
            }

            return result;
        }
    }

    public override void Reset()
    {
        base.Reset();
        Clear();
    }

    protected override CacheItem DoGetItem(string key)
    {
        lock (_lock)
        {
            if (!_entries.TryGetValue(key, out var node))
            {
                return CacheItem.CreateMiss(key, TimeProvider);
            }

            var entry = node.Value.Entry;
            if (IsExpired(entry.Expiry))
            {
                RemoveNode(key);
                return CacheItem.CreateMiss(key, TimeProvider);
            }

            _lruOrder.Remove(node);
            _lruOrder.AddFirst(node);

            return CacheItem.CreateHit(
                key,
                ExtractValue(entry),
                entry.Expiry,
                entry.Metadata,
                TimeProvider);
        }
    }

    protected override bool DoHasItem(string key)
    {
        lock (_lock)
        {
            if (!_entries.TryGetValue(key, out var node))
            {
                return false;
            }

            if (IsExpired(node.Value.Entry.Expiry))
            {
                RemoveNode(key);
                return false;
            }

            return true;
        }
    }

    protected override bool DoClear()
    {
        lock (_lock)
        {
            _entries.Clear();
            _lruOrder.Clear();
            return true;
        }
    }

    protected override bool DoDeleteItem(string key)
    {
        lock (_lock)
        {
            RemoveNode(key);
            return true;
        }
    }

    protected override bool DoSave(CacheItem item)
    {
        if (IsExpired(item.Expiry))
        {
            DoDeleteItem(item.Key);
            return true;
        }

        var metadata = BuildMetadata(item);
        byte[]? payload = null;
        if (_storeSerialized)
        {
            var envelope = JsonCacheMarshaller.Pack(item.RawValue, item.Expiry, metadata);
            payload = _marshaller.Marshall(envelope);
        }

        var entry = new StoredEntry(
            _storeSerialized ? null : item.RawValue,
            payload,
            item.Expiry,
            metadata);

        lock (_lock)
        {
            RemoveNode(item.Key);

            if (_maxItems > 0 && _entries.Count >= _maxItems && _lruOrder.Last is { } oldest)
            {
                RemoveNode(oldest.Value.Key);
            }

            var node = new LinkedListNode<(string Key, StoredEntry Entry)>((item.Key, entry));
            _lruOrder.AddFirst(node);
            _entries[item.Key] = node;
            return true;
        }
    }

    private object? ExtractValue(StoredEntry entry)
    {
        if (!_storeSerialized)
        {
            return entry.Value;
        }

        if (entry.SerializedPayload is null)
        {
            return null;
        }

        var envelope = _marshaller.Unmarshall(entry.SerializedPayload);
        return JsonCacheMarshaller.Unpack(envelope);
    }

    private void RemoveNode(string key)
    {
        if (_entries.Remove(key, out var node))
        {
            _lruOrder.Remove(node);
        }
    }

    private static IReadOnlyDictionary<string, object?> BuildMetadata(CacheItem item)
    {
        var meta = new Dictionary<string, object?>(item.Metadata, StringComparer.Ordinal);
        if (item.PendingTags.Count > 0)
        {
            meta[CacheMetadataKeys.Tags] = item.PendingTags.ToArray();
        }

        return meta;
    }
}
