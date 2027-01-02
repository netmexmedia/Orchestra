using Orchestra.Component.Clock;
using Orchestra.Component.Clock.Exception;
using Orchestra.Contracts.Clock;
using Xunit;
using InvalidTimeZoneException = Orchestra.Component.Clock.Exception.InvalidTimeZoneException;

namespace Orchestra.Tests.Component.Clock;

using Clock = Orchestra.Component.Clock.Clock;

public sealed class ClockTests
{
    [Fact]
    public async Task SystemClock_SupportsTimeZonesSleepAndWithTimeZone()
    {
        var utcClock = new SystemClock();
        Assert.Equal(TimeSpan.Zero, utcClock.Now.Offset);
        Assert.Equal(TimeZoneInfo.Utc, utcClock.TimeZone);

        var amsterdamClock = utcClock.WithTimeZone("Europe/Amsterdam");
        var typedAmsterdam = Assert.IsType<SystemClock>(amsterdamClock);
        Assert.Equal("Europe/Amsterdam", typedAmsterdam.TimeZone.Id);

        await utcClock.SleepAsync(TimeSpan.FromMilliseconds(5));
        await utcClock.SleepAsync(0.005);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => utcClock.SleepAsync(TimeSpan.FromMilliseconds(-1)));
    }

    [Fact]
    public void SystemClock_ThrowsInvalidTimeZoneExceptionForUnknownZone()
    {
        var ex = Assert.Throws<InvalidTimeZoneException>(() => new SystemClock("Invalid/NonExistent_Zone"));
        Assert.IsAssignableFrom<ClockException>(ex);
        Assert.IsAssignableFrom<IClockException>(ex);
        Assert.Equal("Invalid/NonExistent_Zone", ex.TimeZoneId);
    }

    [Fact]
    public void NativeClock_InheritsSystemClockBehavior()
    {
        IClock clock = new NativeClock("Europe/Amsterdam");
        var native = Assert.IsType<NativeClock>(clock);
        Assert.Equal("Europe/Amsterdam", native.TimeZone.Id);
        Assert.Equal(clock.Now.ToUniversalTime().UtcDateTime.Date, clock.UtcNow.UtcDateTime.Date);
    }

    [Fact]
    public async Task MonotonicClock_AdvancesMonotonicallyAndSupportsWithTimeZone()
    {
        var clock = new MonotonicClock("Europe/Amsterdam");
        var t1 = clock.Now;

        await clock.SleepAsync(TimeSpan.FromMilliseconds(15));
        var t2 = clock.Now;

        Assert.True(t2 >= t1);
        Assert.Equal("Europe/Amsterdam", clock.TimeZone.Id);

        var utcVariant = Assert.IsType<MonotonicClock>(clock.WithTimeZone(TimeZoneInfo.Utc));
        Assert.Equal(TimeSpan.Zero, utcVariant.Now.Offset);
    }

    [Fact]
    public async Task MockClock_AdvancesModifiesSetsTimeAndHandlesTimeZones()
    {
        var start = new DateTimeOffset(2026, 12, 27, 1, 0, 0, TimeSpan.Zero);
        var clock = new MockClock(start);

        Assert.Equal(start, clock.Now);
        Assert.Equal(start, clock.UtcNow);

        clock.Advance(TimeSpan.FromMinutes(15));
        Assert.Equal(start.AddMinutes(15), clock.Now);

        clock.Modify(TimeSpan.FromMinutes(-5));
        Assert.Equal(start.AddMinutes(10), clock.Now);

        await clock.SleepAsync(TimeSpan.FromHours(2));
        Assert.Equal(start.AddHours(2).AddMinutes(10), clock.Now);

        await clock.SleepAsync(30.5);
        Assert.Equal(start.AddHours(2).AddMinutes(10).AddSeconds(30.5), clock.Now);

        var amsterdam = Assert.IsType<MockClock>(clock.WithTimeZone("Europe/Amsterdam"));
        Assert.Equal("Europe/Amsterdam", amsterdam.TimeZone.Id);
        Assert.Equal(clock.UtcNow, amsterdam.UtcNow);

        var target = start.AddDays(1);
        clock.SetTime(target);
        Assert.Equal(target, clock.Now);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => clock.SleepAsync(TimeSpan.FromSeconds(-1)));

        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        await Assert.ThrowsAsync<OperationCanceledException>(
            () => clock.SleepAsync(TimeSpan.FromSeconds(1), cts.Token));
    }

    [Fact]
    public async Task MockClock_IsThreadSafeUnderConcurrentAdvances()
    {
        var start = new DateTimeOffset(2026, 12, 29, 0, 0, 0, TimeSpan.Zero);
        var clock = new MockClock(start);

        var tasks = Enumerable.Range(0, 100)
            .Select(_ => Task.Run(() => clock.Advance(TimeSpan.FromSeconds(1))));

        await Task.WhenAll(tasks);

        Assert.Equal(start.AddSeconds(100), clock.Now);
    }

    [Fact]
    public async Task AmbientClock_IsolatesPerAsyncFlowAndRestoresPreviousClock()
    {
        Clock.Reset();
        Assert.IsType<NativeClock>(Clock.Get());

        var fixedTime = new DateTimeOffset(2026, 12, 29, 20, 0, 0, TimeSpan.Zero);
        var mock = new MockClock(fixedTime);

        using (Clock.Use(mock))
        {
            Assert.Same(mock, Clock.Get());
            Assert.Equal(fixedTime, Clock.Now);
            Assert.Equal(fixedTime, Clock.UtcNow);

            await Clock.SleepAsync(TimeSpan.FromMinutes(10));
            Assert.Equal(fixedTime.AddMinutes(10), Clock.Now);

            var nestedTime = fixedTime.AddDays(2);
            using (Clock.Use(new MockClock(nestedTime)))
            {
                Assert.Equal(nestedTime, Clock.Now);
            }

            Assert.Equal(fixedTime.AddMinutes(10), Clock.Now);
        }

        Assert.IsType<NativeClock>(Clock.Get());
    }

    [Fact]
    public void ClockTimeProvider_ExposesClockTimeAndTimeZone()
    {
        var fixedTime = new DateTimeOffset(2026, 12, 29, 12, 0, 0, TimeSpan.Zero);
        var mock = new MockClock(fixedTime, "Europe/Amsterdam");
        var provider = mock.AsTimeProvider();

        Assert.Equal("Europe/Amsterdam", provider.LocalTimeZone.Id);
        Assert.Equal(fixedTime, provider.GetUtcNow());

        mock.Advance(TimeSpan.FromHours(3));
        Assert.Equal(fixedTime.AddHours(3), provider.GetUtcNow());
    }
}
