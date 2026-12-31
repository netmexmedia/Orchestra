using Orchestra.Contracts.Broadcast;

namespace Orchestra.Component.Broadcast.Hub;

public sealed record BroadcastTraceEntry(
    string HubUrl,
    Update Update,
    string ReturnedId,
    DateTimeOffset PublishedAt,
    TimeSpan Duration);