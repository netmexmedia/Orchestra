namespace Orchestra.Contracts.Service;

[AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
public class AsEventListenerAttribute(Type? eventType = null, string? method = null, int priority = 0) : Attribute
{
    public Type? EventType { get; } = eventType;
    public string? Method { get; } = method;
    public int Priority { get; } = priority;
}