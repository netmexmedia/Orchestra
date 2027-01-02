using Orchestra.Component.Clock.Internal;
using Orchestra.Contracts.Clock;

namespace Orchestra.Component.Clock;

public class SystemClock(TimeZoneInfo? timeZone = null) : IClock
{
    private readonly TimeZoneInfo _tz = timeZone ?? TimeZoneInfo.Utc;

    public SystemClock(string timeZoneId)
        : this(TimeZoneResolver.Resolve(timeZoneId))
    {
    }

    public TimeZoneInfo TimeZone => _tz;

    public DateTimeOffset Now => TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, _tz);

    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;

    public Task SleepAsync(TimeSpan duration, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(duration, TimeSpan.Zero);
        return Task.Delay(duration, cancellationToken);
    }

    public Task SleepAsync(double seconds, CancellationToken cancellationToken = default)
        => SleepAsync(TimeSpan.FromSeconds(seconds), cancellationToken);

    public IClock WithTimeZone(TimeZoneInfo timeZone)
    {
        ArgumentNullException.ThrowIfNull(timeZone);
        return new SystemClock(timeZone);
    }

    public IClock WithTimeZone(string timeZoneId)
        => new SystemClock(TimeZoneResolver.Resolve(timeZoneId));
}