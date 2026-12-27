namespace Orchestra.Bridge.EntityFrameworkCore.Profiling;

public sealed record DbQueryRecord(
    string Sql,
    IReadOnlyDictionary<string, object?> Parameters,
    double DurationMs,
    bool IsError,
    string? ErrorMessage,
    DateTimeOffset ExecutedAt);