namespace Orchestra.Bridge.EntityFrameworkCore.Attribute;

[AttributeUsage(AttributeTargets.Property)]
public class ColumnAttribute(string? name = null, int length = 0, bool nullable = false, bool unique = false) : System.Attribute
{
    public string? Name { get; } = name;
    public int Length { get; } = length;
    public bool Nullable { get; } = nullable;
    public bool Unique { get; } = unique;
}