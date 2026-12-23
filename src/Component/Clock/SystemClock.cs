using Orchestra.Contracts.Clock;

namespace Orchestra.Component.Clock;

public class SystemClock(TimeZoneInfo? timeZone = null) : IClock
{
    private readonly TimeZoneInfo _tz = timeZone ?? TimeZoneInfo.Utc;

    public DateTimeOffset Now => TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, _tz);
}