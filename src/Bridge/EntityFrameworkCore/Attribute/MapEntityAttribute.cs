namespace Orchestra.Bridge.EntityFrameworkCore.Attribute;

[AttributeUsage(AttributeTargets.Parameter)]
public class MapEntityAttribute(string? key = null) : System.Attribute
{
    public string? Key { get; } = key;
}