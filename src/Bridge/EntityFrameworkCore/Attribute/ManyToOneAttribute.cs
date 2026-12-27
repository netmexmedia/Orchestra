using Microsoft.EntityFrameworkCore;

namespace Orchestra.Bridge.EntityFrameworkCore.Attribute;

[AttributeUsage(AttributeTargets.Property)]
public class ManyToOneAttribute(
    string? inversedBy = null,
    DeleteBehavior onDelete = DeleteBehavior.Restrict) : System.Attribute
{
    public string? InversedBy { get; } = inversedBy;
    public DeleteBehavior OnDelete { get; } = onDelete;
}