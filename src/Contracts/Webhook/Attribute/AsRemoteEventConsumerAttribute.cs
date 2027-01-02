namespace Orchestra.Contracts.Webhook.Attribute;

[AttributeUsage(AttributeTargets.Class, AllowMultiple = true, Inherited = false)]
public sealed class AsRemoteEventConsumerAttribute(string type = "default") : System.Attribute
{
    public string Type { get; } = string.IsNullOrWhiteSpace(type)
        ? throw new ArgumentException("Webhook consumer type cannot be null or whitespace.", nameof(type))
        : type;
}