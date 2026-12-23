namespace Orchestra.Bundle.WebProfilerBundle;

public record RequestProfile(
    string Token,
    DateTime TimestampUtc,
    string Method,
    string PathInfo,
    string MatchedRoute,
    string Controller,
    int StatusCode,
    double DurationMs,
    string? UserIdentifier,
    IReadOnlyList<string> UserRoles
);