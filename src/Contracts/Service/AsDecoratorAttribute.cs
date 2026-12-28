namespace Orchestra.Contracts.Service;

[AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
public class AsDecoratorAttribute(Type decorates, int priority = 0) : Attribute
{
    public Type Decorates { get; } = decorates;
    public int Priority { get; } = priority;
}