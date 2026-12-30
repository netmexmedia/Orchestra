namespace Orchestra.Contracts.Messenger;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public sealed class AsMessageHandlerAttribute(
    Type? messageType = null,
    string? method = null,
    int priority = 0,
    bool async = false,
    string? bus = null,
    string? fromTransport = null) : Attribute
{
    public Type? MessageType { get; } = messageType;
    public string? Method { get; } = method;
    public int Priority { get; } = priority;
    public bool Async { get; } = async;
    public string? Bus { get; } = bus;
    public string? FromTransport { get; } = fromTransport;
}