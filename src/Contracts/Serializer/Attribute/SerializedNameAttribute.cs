namespace Orchestra.Contracts.Serializer.Attribute;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
public sealed class SerializedNameAttribute : System.Attribute
{
    public SerializedNameAttribute(string serializedName)
    {
        if (string.IsNullOrWhiteSpace(serializedName))
            throw new ArgumentException("Serialized name cannot be null or whitespace.", nameof(serializedName));

        SerializedName = serializedName;
    }

    public string SerializedName { get; }
}