namespace Orchestra.Contracts.Scheduler;

public interface ISchedule
{
    string Name { get; }

    IReadOnlyList<IRecurringMessage> RecurringMessages { get; }

    TimeZoneInfo TimeZone { get; }

    DateTimeOffset? FirstRunAt { get; }

    void Add(params IRecurringMessage[] messages);

    void Clear();

    ISchedule Before(Func<MessageContext, object?, object?> callback);

    ISchedule After(Func<MessageContext, object?, object?> callback);

    IReadOnlyList<Func<MessageContext, object?, object?>> BeforeCallbacks { get; }

    IReadOnlyList<Func<MessageContext, object?, object?>> AfterCallbacks { get; }
}