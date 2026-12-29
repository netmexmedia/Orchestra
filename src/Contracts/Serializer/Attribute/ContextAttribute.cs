namespace Orchestra.Contracts.Serializer.Attribute;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Property | AttributeTargets.Method, AllowMultiple = true, Inherited = true)]
public sealed class ContextAttribute : System.Attribute
{
    public ContextAttribute(string key, object? value, params string[] groups)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        Key = key;
        Value = value;
        Groups = groups;
    }

    public string Key { get; }
    public object? Value { get; }
    public IReadOnlyList<string> Groups { get; }
}