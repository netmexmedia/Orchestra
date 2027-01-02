namespace Orchestra.Contracts.Serializer.Attribute;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Property | AttributeTargets.Method, AllowMultiple = true, Inherited = true)]
public sealed class GroupsAttribute(params string[] groups) : System.Attribute
{
    public IReadOnlyList<string> Groups { get; } = groups;
}