namespace Orchestra.Contracts.Messenger.Stamp;

public sealed record HandledStamp(object? Result, string HandlerName) : IStamp;