namespace Orchestra.Contracts.Messenger.Stamp;

public sealed record SentToFailureTransportStamp(string OriginalReceiverName) : IStamp;