namespace Orchestra.Component.Clock;

public class NativeClock : SystemClock
{
    public NativeClock(TimeZoneInfo? timeZone = null)
        : base(timeZone)
    {
    }

    public NativeClock(string timeZoneId)
        : base(timeZoneId)
    {
    }
}