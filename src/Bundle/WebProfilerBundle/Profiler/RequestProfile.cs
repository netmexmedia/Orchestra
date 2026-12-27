namespace Orchestra.Bundle.WebProfilerBundle.Profiler;

public sealed record RequestProfile(
    string Token,
    DateTime TimestampUtc,
    string Method,
    string PathInfo,
    string MatchedRoute,
    string Controller,
    int StatusCode,
    double DurationMs,
    string? UserIdentifier,
    IReadOnlyList<string> UserRoles,
    IReadOnlyDictionary<string, IReadOnlyDictionary<string, object?>>? CollectorData = null
);