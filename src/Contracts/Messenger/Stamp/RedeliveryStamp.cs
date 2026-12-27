namespace Orchestra.Contracts.Messenger.Stamp;

public sealed record RedeliveryStamp(int RetryCount, DateTimeOffset RedeliveredAt) : IStamp;