namespace Orchestra.Contracts.Messenger.Stamp;

public sealed record SerializerStamp(IReadOnlyDictionary<string, object?> Context) : IStamp;