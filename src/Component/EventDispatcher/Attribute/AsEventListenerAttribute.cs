namespace Orchestra.Component.EventDispatcher.Attribute;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true, Inherited = false)]
public sealed class AsEventListenerAttribute : System.Attribute
{
    public Type? EventType { get; init; }
    public string? Method { get; init; }
    public int Priority { get; init; }
    public string? Dispatcher { get; init; }

    public AsEventListenerAttribute()
    {
    }

    public AsEventListenerAttribute(Type eventType, string? method = null, int priority = 0, string? dispatcher = null)
    {
        EventType = eventType;
        Method = method;
        Priority = priority;
        Dispatcher = dispatcher;
    }
}