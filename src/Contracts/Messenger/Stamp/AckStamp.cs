namespace Orchestra.Contracts.Messenger.Stamp;

public sealed record AckStamp(bool IsAcknowledged, Exception? Error = null) : IStamp;