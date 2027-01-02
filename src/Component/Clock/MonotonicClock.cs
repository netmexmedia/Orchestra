using System.Diagnostics;
using Orchestra.Component.Clock.Internal;
using Orchestra.Contracts.Clock;

namespace Orchestra.Component.Clock;

public sealed class MonotonicClock : IClock
{
    private readonly DateTimeOffset _startUtc;
    private readonly long _startTimestamp;
    private readonly TimeZoneInfo _tz;

    public MonotonicClock(TimeZoneInfo? timeZone = null)
        : this(DateTimeOffset.UtcNow, Stopwatch.GetTimestamp(), timeZone ?? TimeZoneInfo.Utc)
    {
    }

    public MonotonicClock(string timeZoneId)
        : this(TimeZoneResolver.Resolve(timeZoneId))
    {
    }

    private MonotonicClock(DateTimeOffset startUtc, long startTimestamp, TimeZoneInfo timeZone)
    {
        _startUtc = startUtc;
        _startTimestamp = startTimestamp;
        _tz = timeZone;
    }

    public TimeZoneInfo TimeZone => _tz;

    public DateTimeOffset Now
    {
        get
        {
            var elapsed = Stopwatch.GetElapsedTime(_startTimestamp);
            return TimeZoneInfo.ConvertTime(_startUtc.Add(elapsed), _tz);
        }
    }

    public DateTimeOffset UtcNow => _startUtc.Add(Stopwatch.GetElapsedTime(_startTimestamp));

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
        return new MonotonicClock(_startUtc, _startTimestamp, timeZone);
    }

    public IClock WithTimeZone(string timeZoneId)
        => WithTimeZone(TimeZoneResolver.Resolve(timeZoneId));
}