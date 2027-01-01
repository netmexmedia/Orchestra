using Orchestra.Component.Clock;
using Orchestra.Component.Scheduler.Exception;
using Orchestra.Contracts.Clock;

namespace Orchestra.Component.Scheduler;

public class RecurringTask
{
    private readonly Lock _lock = new();
    private DateTimeOffset? _lastRunUtc;
    private DateTimeOffset _nextRunUtc;

    public RecurringTask(
        string name,
        TimeSpan interval,
        Func<object> messageFactory,
        string description = "",
        DateTimeOffset? firstRunUtc = null,
        IClock? clock = null)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new InvalidArgumentException("Task name cannot be empty.");
        }

        if (interval <= TimeSpan.Zero)
        {
            throw new InvalidArgumentException("Interval must be greater than zero.");
        }

        Name = name;
        Interval = interval;
        MessageFactory = messageFactory ?? throw new ArgumentNullException(nameof(messageFactory));
        Description = description ?? string.Empty;

        var now = (clock ?? new SystemClock()).UtcNow;
        _nextRunUtc = firstRunUtc ?? now.Add(interval);
    }

    public string Name { get; }

    public TimeSpan Interval { get; }

    public Func<object> MessageFactory { get; }

    public string Description { get; }

    public DateTimeOffset? LastRunUtc
    {
        get
        {
            lock (_lock)
            {
                return _lastRunUtc;
            }
        }
    }

    public DateTimeOffset NextRunUtc
    {
        get
        {
            lock (_lock)
            {
                return _nextRunUtc;
            }
        }
    }

    public bool IsDue(DateTimeOffset now)
    {
        lock (_lock)
        {
            return now >= _nextRunUtc;
        }
    }

    public void MarkExecuted(DateTimeOffset now)
    {
        lock (_lock)
        {
            _lastRunUtc = now;
            _nextRunUtc = now.Add(Interval);
        }
    }
}