namespace Orchestra.Contracts.Service;

[AttributeUsage(AttributeTargets.Method | AttributeTargets.Property)]
public class SubscribedServiceAttribute(
    string? key = null,
    Type? serviceType = null,
    bool nullable = false) : Attribute
{
    public string? Key { get; } = key;
    public Type? ServiceType { get; } = serviceType;
    public bool Nullable { get; } = nullable;
}