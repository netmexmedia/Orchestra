namespace Orchestra.Bridge.EntityFrameworkCore.Attribute;

[AttributeUsage(AttributeTargets.Class)]
public class EntityAttribute(string? tableName = null, Type? repositoryClass = null) : System.Attribute
{
    public string? TableName { get; } = tableName;
    public Type? RepositoryClass { get; } = repositoryClass;
}