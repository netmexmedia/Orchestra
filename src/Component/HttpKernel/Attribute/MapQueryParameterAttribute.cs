namespace Orchestra.Component.HttpKernel.Attribute;

[AttributeUsage(AttributeTargets.Parameter)]
public class MapQueryParameterAttribute(string? name = null) : System.Attribute
{
    public string? Name { get; } = name;
}