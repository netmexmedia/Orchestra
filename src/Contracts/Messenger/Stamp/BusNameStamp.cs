namespace Orchestra.Contracts.Messenger.Stamp;

public sealed record BusNameStamp(string BusName) : IStamp;