using System.Globalization;
using Orchestra.Contracts.Cache;

namespace Orchestra.Component.Cache;

public sealed class CacheItem : ICacheItem
{
    private static readonly IReadOnlyDictionary<string, object?> EmptyMetadata =
        new Dictionary<string, object?>(0);

    private readonly TimeProvider _timeProvider;
    private object? _value;
    private HashSet<string>? _tags;

    internal CacheItem(
        string key,
        object? value,
        bool isHit,
        DateTimeOffset? expiry = null,
        IReadOnlyDictionary<string, object?>? metadata = null,
        TimeProvider? timeProvider = null)
    {
        CacheKeyValidator.ValidateKey(key);
        Key = key;
        _value = value;
        IsHit = isHit;
        Expiry = expiry;
        Metadata = metadata ?? EmptyMetadata;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public string Key { get; }

    public bool IsHit { get; }

    internal DateTimeOffset? Expiry { get; private set; }

    internal bool HasExplicitExpiry { get; private set; }

    internal IReadOnlyDictionary<string, object?> Metadata { get; set; }

    internal IReadOnlyCollection<string> PendingTags =>
        _tags is null ? Array.Empty<string>() : _tags;

    internal object? RawValue => _value;

    public object? Get() => IsHit ? _value : null;

    public T? Get<T>()
    {
        if (!IsHit || _value is null)
        {
            return default;
        }

        if (_value is T typed)
        {
            return typed;
        }

        var targetType = Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T);
        if (targetType.IsInstanceOfType(_value))
        {
            return (T)_value;
        }

        if (_value is IConvertible && typeof(IConvertible).IsAssignableFrom(targetType))
        {
            return (T)Convert.ChangeType(_value, targetType, CultureInfo.InvariantCulture);
        }

        throw new InvalidCastException(
            $"Cached value for key \"{Key}\" of type \"{_value.GetType().FullName}\" cannot be cast to \"{typeof(T).FullName}\".");
    }

    public ICacheItem Set(object? value)
    {
        _value = value;
        return this;
    }

    public ICacheItem ExpiresAt(DateTimeOffset? expiration)
    {
        Expiry = expiration;
        HasExplicitExpiry = true;
        return this;
    }

    public ICacheItem ExpiresAfter(TimeSpan? time)
    {
        HasExplicitExpiry = true;
        Expiry = time.HasValue ? _timeProvider.GetUtcNow().Add(time.Value) : null;
        return this;
    }

    public ICacheItem ExpiresAfter(int? seconds)
    {
        HasExplicitExpiry = true;
        Expiry = seconds.HasValue ? _timeProvider.GetUtcNow().AddSeconds(seconds.Value) : null;
        return this;
    }

    public ICacheItem Tag(params string[] tags) => Tag((IEnumerable<string>)tags);

    public ICacheItem Tag(IEnumerable<string> tags)
    {
        ArgumentNullException.ThrowIfNull(tags);

        foreach (var tag in tags)
        {
            CacheKeyValidator.ValidateTag(tag);
            _tags ??= new HashSet<string>(StringComparer.Ordinal);
            _tags.Add(tag);
        }

        return this;
    }

    public IReadOnlyCollection<string> GetTags()
    {
        if (_tags is not null && _tags.Count > 0)
        {
            return _tags.ToArray();
        }

        if (Metadata.TryGetValue(CacheMetadataKeys.Tags, out var metaTags) &&
            metaTags is IEnumerable<string> storedTags)
        {
            return storedTags.ToArray();
        }

        return Array.Empty<string>();
    }

    internal static CacheItem CreateMiss(string key, TimeProvider? timeProvider = null) =>
        new(key, value: null, isHit: false, timeProvider: timeProvider);

    internal static CacheItem CreateHit(
        string key,
        object? value,
        DateTimeOffset? expiry = null,
        IReadOnlyDictionary<string, object?>? metadata = null,
        TimeProvider? timeProvider = null) =>
        new(key, value, isHit: true, expiry: expiry, metadata: metadata, timeProvider: timeProvider);
}
