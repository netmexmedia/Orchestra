namespace Orchestra.Contracts.Service;

[AttributeUsage(AttributeTargets.Parameter)]
public class TargetAttribute(string name) : Attribute
{
    public string Name { get; } = name;
}