namespace Orchestra.Component.Lock.Store;

public sealed record LockTraceEntry(
    string Operation,
    string Resource,
    bool Succeeded,
    TimeSpan Duration,
    DateTimeOffset Timestamp,
    string? ErrorMessage = null);