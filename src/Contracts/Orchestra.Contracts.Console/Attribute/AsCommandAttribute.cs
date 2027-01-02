namespace Orchestra.Contracts.Console.Attribute;

[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class AsCommandAttribute(string name, string description = "") : System.Attribute
{
    public string Name { get; } = name;
    public string Description { get; } = description;
    public string[] Aliases { get; init; } = [];
    public bool Hidden { get; init; }
}