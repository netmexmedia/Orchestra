namespace Orchestra.Contracts.Messenger;

[AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
public class AsMessageHandlerAttribute(Type? messageType = null, string? method = null, int priority = 0, bool async = false) : Attribute
{
    public Type? MessageType { get; } = messageType;
    public string? Method { get; } = method;
    public int Priority { get; } = priority;
    public bool Async { get; } = async;
}