using Orchestra.Contracts.Scheduler;

namespace Orchestra.Component.Scheduler.Event;

public sealed class FailureEvent(string scheduleName, MessageContext context, object message, System.Exception exception)
    : Orchestra.Contracts.EventDispatcher.Event
{
    public string ScheduleName { get; } = scheduleName;

    public MessageContext Context { get; } = context;

    public object Message { get; } = message;

    public System.Exception Exception { get; } = exception;
}