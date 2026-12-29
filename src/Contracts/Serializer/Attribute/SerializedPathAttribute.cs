namespace Orchestra.Contracts.Serializer.Attribute;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
public sealed class SerializedPathAttribute : System.Attribute
{
    public SerializedPathAttribute(string serializedPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(serializedPath);
        SerializedPath = serializedPath;
    }

    public string SerializedPath { get; }
}