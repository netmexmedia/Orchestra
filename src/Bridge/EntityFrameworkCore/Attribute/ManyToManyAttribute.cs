namespace Orchestra.Bridge.EntityFrameworkCore.Attribute;

[AttributeUsage(AttributeTargets.Property)]
public class ManyToManyAttribute(
    string? inversedBy = null,
    string? mappedBy = null,
    string? joinTable = null) : System.Attribute
{
    public string? InversedBy { get; } = inversedBy;
    public string? MappedBy { get; } = mappedBy;
    public string? JoinTable { get; } = joinTable;
}