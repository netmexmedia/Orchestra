using Orchestra.Component.Clock;

namespace Orchestra.Tests.Component.Clock;

public sealed class MockClockTests
{
    [Fact]
    public void MockClock_AdvancesDeterministically()
    {
        var start = new DateTimeOffset(2026, 12, 23, 12, 0, 0, TimeSpan.Zero);
        var clock = new MockClock(start);

        clock.Advance(TimeSpan.FromMinutes(45));

        Assert.Equal(start.AddMinutes(45), clock.Now);
    }
}