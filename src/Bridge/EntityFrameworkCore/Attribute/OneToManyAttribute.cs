using Microsoft.EntityFrameworkCore;

namespace Orchestra.Bridge.EntityFrameworkCore.Attribute;

[AttributeUsage(AttributeTargets.Property)]
public class OneToManyAttribute(
    string mappedBy,
    DeleteBehavior onDelete = DeleteBehavior.Cascade) : System.Attribute
{
    public string MappedBy { get; } = mappedBy;
    public DeleteBehavior OnDelete { get; } = onDelete;
}