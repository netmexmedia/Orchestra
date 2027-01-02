namespace Orchestra.Component.Cache.Marshaller;

public sealed record CacheEnvelope(
    string? TypeName,
    string? SerializedValue,
    DateTimeOffset? Expiry,
    IReadOnlyDictionary<string, object?>? Metadata);