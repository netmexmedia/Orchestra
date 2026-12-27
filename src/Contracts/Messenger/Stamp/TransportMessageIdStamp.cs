namespace Orchestra.Contracts.Messenger.Stamp;

public sealed record TransportMessageIdStamp(string Id) : IStamp;