namespace Orchestra.Component.Lock.Store;

internal sealed record LockEntry(Guid OwnerToken, DateTimeOffset ExpiresAt);