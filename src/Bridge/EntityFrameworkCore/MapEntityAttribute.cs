namespace Orchestra.Bridge.EntityFrameworkCore;

[AttributeUsage(AttributeTargets.Parameter)]
public class MapEntityAttribute(string? key = null) : Attribute
{
    public string? Key { get; } = key;
}