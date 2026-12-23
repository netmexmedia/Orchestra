namespace Orchestra.Bridge.EntityFrameworkCore;

[AttributeUsage(AttributeTargets.Class)]
public class EntityAttribute(string? tableName = null) : Attribute
{
    public string? TableName { get; } = tableName;
}