namespace Orchestra.Component.Cache.Adapter;

public sealed record CacheTraceEntry(
    string Operation,
    IReadOnlyList<string> Keys,
    int Hits,
    int Misses,
    TimeSpan Duration);