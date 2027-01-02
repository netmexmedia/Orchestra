namespace Orchestra.Contracts.Messenger.Stamp;

public sealed record SentStamp(string TransportName, string? SenderAlias = null) : IStamp;