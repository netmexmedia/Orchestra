namespace Orchestra.Component.Console.Attribute;

[AttributeUsage(AttributeTargets.Class)]
public class AsCommandAttribute(string name, string description = "") : System.Attribute
{
    public string Name { get; } = name;
    public string Description { get; } = description;
}