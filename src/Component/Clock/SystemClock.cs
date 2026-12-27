using Orchestra.Contracts.Clock;
using InvalidTimeZoneException = Orchestra.Component.Clock.Exception.InvalidTimeZoneException;

namespace Orchestra.Component.Clock;

public class SystemClock(TimeZoneInfo? timeZone = null) : IClock
{
    private readonly TimeZoneInfo _tz = timeZone ?? TimeZoneInfo.Utc;

    public SystemClock(string timeZoneId)
        : this(ResolveTimeZone(timeZoneId))
    {
    }

    public TimeZoneInfo TimeZone => _tz;

    public DateTimeOffset Now => TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, _tz);

    public Task SleepAsync(TimeSpan duration, CancellationToken cancellationToken = default)
        => Task.Delay(duration, cancellationToken);

    private static TimeZoneInfo ResolveTimeZone(string timeZoneId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(timeZoneId);

        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        }
        catch (TimeZoneNotFoundException ex)
        {
            throw new InvalidTimeZoneException(timeZoneId, ex);
        }
    }
}