namespace Orchestra.Contracts.Serializer;

[AttributeUsage(AttributeTargets.Property)]
public class GroupsAttribute(params string[] groups) : Attribute
{
    public IReadOnlyList<string> Groups { get; } = groups;
}