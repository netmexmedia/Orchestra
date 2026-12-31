using Orchestra.Contracts.HttpClient;

namespace Orchestra.Component.HttpClient;

public sealed record HttpTraceEntry(
    string Method,
    string Url,
    HttpClientOptions? Options,
    IResponse Response,
    DateTimeOffset StartedAt);