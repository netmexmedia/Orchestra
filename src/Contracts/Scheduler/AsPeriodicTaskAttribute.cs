namespace Orchestra.Contracts.Scheduler;

[AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
public class AsPeriodicTaskAttribute(int everySeconds, string? description = null) : Attribute
{
    public int EverySeconds { get; } = everySeconds;
    public string Description { get; } = description ?? string.Empty;
}