namespace Orchestra.Contracts.Service;

[AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
public class AsAliasAttribute(Type? id = null) : Attribute
{
    public Type? Id { get; } = id;
}