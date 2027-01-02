using Orchestra.Component.Scheduler.Exception;
using Orchestra.Contracts.Scheduler;

namespace Orchestra.Component.Scheduler.Trigger;

public sealed class JitterTrigger : ITrigger
{
    private readonly Lock _lock = new();
    private readonly Random _random;

    public JitterTrigger(ITrigger inner, TimeSpan maxJitter, int? seed = null)
    {
        Inner = inner ?? throw new ArgumentNullException(nameof(inner));
        if (maxJitter < TimeSpan.Zero)
        {
            throw new InvalidArgumentException("Max jitter cannot be negative.");
        }

        MaxJitter = maxJitter;
        _random = seed.HasValue ? new Random(seed.Value) : Random.Shared;
    }

    public ITrigger Inner { get; }

    public TimeSpan MaxJitter { get; }

    public DateTimeOffset? GetNextRunDate(DateTimeOffset lastRun)
    {
        var next = Inner.GetNextRunDate(lastRun);
        if (!next.HasValue || MaxJitter == TimeSpan.Zero)
        {
            return next;
        }

        double ratio;
        lock (_lock)
        {
            ratio = _random.NextDouble();
        }

        var jitter = TimeSpan.FromTicks((long)(MaxJitter.Ticks * ratio));
        return next.Value.Add(jitter);
    }

    public override string ToString() => $"{Inner} (+jitter {MaxJitter.TotalSeconds:0.##}s)";
}