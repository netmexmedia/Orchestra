namespace Orchestra.Component.Scheduler;

public class RecurringTask(
    string name,
    TimeSpan interval,
    Func<object> messageFactory,
    string description = "",
    DateTimeOffset? firstRunUtc = null)
{
    public string Name { get; } = name;
    public TimeSpan Interval { get; } = interval;
    public Func<object> MessageFactory { get; } = messageFactory;
    public string Description { get; } = description;
    public DateTimeOffset? LastRunUtc { get; private set; }
    public DateTimeOffset NextRunUtc { get; private set; } = firstRunUtc ?? DateTimeOffset.UtcNow.Add(interval);

    public bool IsDue(DateTimeOffset now) => now >= NextRunUtc;

    public void MarkExecuted(DateTimeOffset now)
    {
        LastRunUtc = now;
        NextRunUtc = now.Add(Interval);
    }
}