using Orchestra.Contracts.Scheduler;

namespace Orchestra.Component.Scheduler.Event;

public sealed class PreRunEvent(string scheduleName, MessageContext context, object message)
    : Orchestra.Contracts.EventDispatcher.Event
{
    public string ScheduleName { get; } = scheduleName;

    public MessageContext Context { get; } = context;

    public object Message { get; set; } = message;
}