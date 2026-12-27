using Orchestra.Contracts.Messenger;

namespace Orchestra.Component.Messenger.Transport;

public sealed record FailedMessageEntry(
    string Id,
    Envelope Envelope,
    string FailureReason,
    DateTimeOffset FailedAt);