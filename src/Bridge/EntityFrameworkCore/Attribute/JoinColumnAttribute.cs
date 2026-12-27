namespace Orchestra.Bridge.EntityFrameworkCore.Attribute;

[AttributeUsage(AttributeTargets.Property)]
public class JoinColumnAttribute(
    string? name = null,
    string? referencedColumnName = null,
    bool nullable = true) : System.Attribute
{
    public string? Name { get; } = name;
    public string? ReferencedColumnName { get; } = referencedColumnName;
    public bool Nullable { get; } = nullable;
}