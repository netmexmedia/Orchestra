using Orchestra.Contracts.Notifier;

namespace Orchestra.Component.Notifier.Transport;

public sealed record NotifierTraceEntry(
    IMessage Message,
    string TransportName,
    DateTimeOffset Timestamp,
    SentMessage? SentMessage = null,
    System.Exception? Error = null);