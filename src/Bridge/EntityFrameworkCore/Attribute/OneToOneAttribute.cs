using Microsoft.EntityFrameworkCore;

namespace Orchestra.Bridge.EntityFrameworkCore.Attribute;

[AttributeUsage(AttributeTargets.Property)]
public class OneToOneAttribute(
    string? inversedBy = null,
    string? mappedBy = null,
    DeleteBehavior onDelete = DeleteBehavior.Cascade) : System.Attribute
{
    public string? InversedBy { get; } = inversedBy;
    public string? MappedBy { get; } = mappedBy;
    public DeleteBehavior OnDelete { get; } = onDelete;
}