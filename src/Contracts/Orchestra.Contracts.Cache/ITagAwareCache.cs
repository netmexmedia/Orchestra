namespace Orchestra.Contracts.Cache;

public interface ITagAwareCache : ICache
{
    bool InvalidateTags(IEnumerable<string> tags);

    bool InvalidateTags(params string[] tags) => InvalidateTags((IEnumerable<string>)tags);

    Task<bool> InvalidateTagsAsync(IEnumerable<string> tags, CancellationToken cancellationToken = default);
}