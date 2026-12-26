namespace Orchestra.Component.EventDispatcher.Exception;

public class EventDispatchException : InvalidOperationException, IEventDispatcherException
{
    public Type? EventType { get; }

    public EventDispatchException(string message, Type? eventType = null)
        : base(message)
    {
        EventType = eventType;
    }

    public EventDispatchException(string message, System.Exception innerException, Type? eventType = null)
        : base(message, innerException)
    {
        EventType = eventType;
    }
}