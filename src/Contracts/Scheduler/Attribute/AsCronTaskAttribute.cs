namespace Orchestra.Contracts.Scheduler.Attribute;

[AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
public sealed class AsCronTaskAttribute(string expression, string? description = null) : System.Attribute
{
    public string Expression { get; } = string.IsNullOrWhiteSpace(expression)
        ? throw new ArgumentException("Cron expression cannot be empty.", nameof(expression))
        : expression;

    public string Description { get; } = description ?? string.Empty;

    public string? Schedule { get; init; }

    public string? TimeZoneId { get; init; }
}