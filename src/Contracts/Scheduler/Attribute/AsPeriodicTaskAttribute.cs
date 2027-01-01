namespace Orchestra.Contracts.Scheduler.Attribute;

[AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
public class AsPeriodicTaskAttribute(int everySeconds, string? description = null) : System.Attribute
{
    public int EverySeconds { get; } = everySeconds > 0
        ? everySeconds
        : throw new ArgumentOutOfRangeException(nameof(everySeconds), "Periodic interval must be greater than zero.");

    public string Description { get; } = description ?? string.Empty;

    public string? Schedule { get; init; }

    public int JitterSeconds { get; init; }
}