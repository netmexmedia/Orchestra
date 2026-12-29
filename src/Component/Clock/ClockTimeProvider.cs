using Orchestra.Contracts.Clock;

namespace Orchestra.Component.Clock;

public sealed class ClockTimeProvider : TimeProvider
{
    private readonly IClock _clock;
    private readonly TimeZoneInfo _localTimeZone;

    public ClockTimeProvider(IClock clock, TimeZoneInfo? localTimeZone = null)
    {
        ArgumentNullException.ThrowIfNull(clock);
        _clock = clock;
        _localTimeZone = localTimeZone ?? (clock switch
        {
            SystemClock sys => sys.TimeZone,
            MonotonicClock mono => mono.TimeZone,
            MockClock mock => mock.TimeZone,
            _ => TimeZoneInfo.Utc,
        });
    }

    public override TimeZoneInfo LocalTimeZone => _localTimeZone;

    public override DateTimeOffset GetUtcNow() => _clock.UtcNow;
}

public static class ClockExtensions
{
    public static TimeProvider AsTimeProvider(this IClock clock, TimeZoneInfo? localTimeZone = null)
        => new ClockTimeProvider(clock, localTimeZone);
}