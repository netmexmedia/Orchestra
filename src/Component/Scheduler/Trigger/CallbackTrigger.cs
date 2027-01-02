using Orchestra.Contracts.Scheduler;

namespace Orchestra.Component.Scheduler.Trigger;

public sealed class CallbackTrigger(Func<DateTimeOffset, DateTimeOffset?> callback, string? description = null) : ITrigger
{
    private readonly Func<DateTimeOffset, DateTimeOffset?> _callback = callback ?? throw new ArgumentNullException(nameof(callback));

    public DateTimeOffset? GetNextRunDate(DateTimeOffset lastRun) => _callback(lastRun);

    public override string ToString() => description ?? "callback";
}