using Orchestra.Component.Clock.Internal;
using Orchestra.Contracts.Clock;

namespace Orchestra.Component.Clock;

public sealed class MockClock : IClock
{
    private readonly Lock _lock = new();
    private DateTimeOffset _now;
    private TimeZoneInfo _tz;

    public MockClock(DateTimeOffset? initialTime = null, TimeZoneInfo? timeZone = null)
    {
        _tz = timeZone ?? TimeZoneInfo.Utc;
        var baseTime = initialTime ?? DateTimeOffset.UtcNow;
        _now = timeZone is not null ? TimeZoneInfo.ConvertTime(baseTime, _tz) : baseTime;
    }

    public MockClock(DateTimeOffset? initialTime, string timeZoneId)
        : this(initialTime, TimeZoneResolver.Resolve(timeZoneId))
    {
    }

    public TimeZoneInfo TimeZone
    {
        get
        {
            lock (_lock)
            {
                return _tz;
            }
        }
    }

    public DateTimeOffset Now
    {
        get
        {
            lock (_lock)
            {
                return _now;
            }
        }
    }

    public DateTimeOffset UtcNow => Now.ToUniversalTime();

    public void Advance(TimeSpan duration)
    {
        lock (_lock)
        {
            _now = _now.Add(duration);
        }
    }

    public void Modify(TimeSpan delta) => Advance(delta);

    public void SetTime(DateTimeOffset time)
    {
        lock (_lock)
        {
            _now = time;
        }
    }

    public Task SleepAsync(TimeSpan duration, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(duration, TimeSpan.Zero);
        cancellationToken.ThrowIfCancellationRequested();
        Advance(duration);
        return Task.CompletedTask;
    }

    public Task SleepAsync(double seconds, CancellationToken cancellationToken = default)
        => SleepAsync(TimeSpan.FromSeconds(seconds), cancellationToken);

    public IClock WithTimeZone(TimeZoneInfo timeZone)
    {
        ArgumentNullException.ThrowIfNull(timeZone);
        lock (_lock)
        {
            return new MockClock(TimeZoneInfo.ConvertTime(_now, timeZone), timeZone);
        }
    }

    public IClock WithTimeZone(string timeZoneId)
        => WithTimeZone(TimeZoneResolver.Resolve(timeZoneId));
}
