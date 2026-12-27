using Orchestra.Component.Clock;
using Orchestra.Component.Clock.Exception;
using Xunit;
using InvalidTimeZoneException = Orchestra.Component.Clock.Exception.InvalidTimeZoneException;

namespace Orchestra.Tests.Component.Clock;

public class ClockTests
{
    [Fact]
    public async Task MockClock_AdvancesAndSetsTimeDeterministically()
    {
        var start = new DateTimeOffset(2026, 12, 27, 1, 0, 0, TimeSpan.Zero);
        var clock = new MockClock(start);

        Assert.Equal(start, clock.Now);

        clock.Advance(TimeSpan.FromMinutes(15));
        Assert.Equal(start.AddMinutes(15), clock.Now);

        await clock.SleepAsync(TimeSpan.FromHours(2));
        Assert.Equal(start.AddHours(2).AddMinutes(15), clock.Now);

        var target = start.AddDays(1);
        clock.SetTime(target);
        Assert.Equal(target, clock.Now);
    }

    [Fact]
    public void SystemClock_SupportsTimeZones_And_ThrowsInvalidTimeZoneException()
    {
        var utcClock = new SystemClock();
        Assert.Equal(TimeSpan.Zero, utcClock.Now.Offset);

        var amsterdamClock = new SystemClock("Europe/Amsterdam");
        Assert.Equal("Europe/Amsterdam", amsterdamClock.TimeZone.Id);

        var ex = Assert.Throws<InvalidTimeZoneException>(() => new SystemClock("Invalid/NonExistent_Zone"));
        Assert.IsAssignableFrom<IClockException>(ex);
        Assert.Equal("Invalid/NonExistent_Zone", ex.TimeZoneId);
    }
}