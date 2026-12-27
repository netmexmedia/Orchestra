namespace Orchestra.Contracts.Messenger.Stamp;

public sealed record ReceivedStamp(string TransportName) : IStamp;