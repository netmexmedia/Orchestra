namespace Orchestra.Contracts.Serializer;

[AttributeUsage(AttributeTargets.Method)]
public class SerializerGroupsAttribute(params string[] groups) : Attribute
{
    public IReadOnlyList<string> Groups { get; } = groups;
}