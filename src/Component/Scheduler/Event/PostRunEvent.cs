using Orchestra.Contracts.Scheduler;

namespace Orchestra.Component.Scheduler.Event;

public sealed class PostRunEvent(string scheduleName, MessageContext context, object message, object? result)
    : Orchestra.Contracts.EventDispatcher.Event
{
    public string ScheduleName { get; } = scheduleName;

    public MessageContext Context { get; } = context;

    public object Message { get; } = message;

    public object? Result { get; } = result;
}