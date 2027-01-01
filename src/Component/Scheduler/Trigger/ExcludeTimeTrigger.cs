using Orchestra.Contracts.Scheduler;

namespace Orchestra.Component.Scheduler.Trigger;

public sealed class ExcludeTimeTrigger : ITrigger
{
    public ExcludeTimeTrigger(ITrigger inner, TimeOnly startExcluded, TimeOnly endExcluded, TimeZoneInfo? timeZone = null)
    {
        Inner = inner ?? throw new ArgumentNullException(nameof(inner));
        StartExcluded = startExcluded;
        EndExcluded = endExcluded;
        TimeZone = timeZone ?? TimeZoneInfo.Utc;
    }

    public ITrigger Inner { get; }

    public TimeOnly StartExcluded { get; }

    public TimeOnly EndExcluded { get; }

    public TimeZoneInfo TimeZone { get; }

    public DateTimeOffset? GetNextRunDate(DateTimeOffset lastRun)
    {
        var candidate = Inner.GetNextRunDate(lastRun);
        var guards = 0;

        while (candidate.HasValue && IsExcluded(candidate.Value) && guards++ < 10_000)
        {
            candidate = Inner.GetNextRunDate(candidate.Value);
        }

        return guards >= 10_000 ? null : candidate;
    }

    private bool IsExcluded(DateTimeOffset value)
    {
        var localTime = TimeOnly.FromDateTime(TimeZoneInfo.ConvertTime(value, TimeZone).DateTime);
        if (StartExcluded <= EndExcluded)
        {
            return localTime >= StartExcluded && localTime <= EndExcluded;
        }

        return localTime >= StartExcluded || localTime <= EndExcluded;
    }

    public override string ToString() => $"{Inner} (exclude {StartExcluded:HH:mm}-{EndExcluded:HH:mm})";
}