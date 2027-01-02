namespace Orchestra.Contracts.Scheduler;

public sealed record MessageContext(
    string ScheduleName,
    string MessageId,
    DateTimeOffset TriggeredAt,
    DateTimeOffset? NextTriggerAt);