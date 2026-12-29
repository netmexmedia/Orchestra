namespace Orchestra.Contracts.Cache;

public interface ICacheItem
{
    string Key { get; }
    
    bool IsHit { get; }

    object? Get();

    T? Get<T>();

    ICacheItem Set(object? value);

    ICacheItem ExpiresAt(DateTimeOffset? expiration);

    ICacheItem ExpiresAfter(TimeSpan? time);

    ICacheItem ExpiresAfter(int? seconds);

    ICacheItem Tag(params string[] tags);

    ICacheItem Tag(IEnumerable<string> tags);

    IReadOnlyCollection<string> GetTags();
}