namespace Orchestra.Component.Console;

[AttributeUsage(AttributeTargets.Class)]
public class AsCommandAttribute(string name, string description = "") : Attribute
{
    public string Name { get; } = name;
    public string Description { get; } = description;
}