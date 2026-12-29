using Orchestra.Contracts.Clock;

namespace Orchestra.Component.Clock;

public static class Clock
{
    private static readonly AsyncLocal<IClock?> CurrentClock = new();
    private static readonly NativeClock DefaultClock = new();

    public static IClock Get() => CurrentClock.Value ?? DefaultClock;

    public static void Set(IClock clock)
    {
        ArgumentNullException.ThrowIfNull(clock);
        CurrentClock.Value = clock;
    }

    public static void Reset() => CurrentClock.Value = null;

    public static IDisposable Use(IClock clock)
    {
        ArgumentNullException.ThrowIfNull(clock);
        var previous = CurrentClock.Value;
        CurrentClock.Value = clock;
        return new ClockScope(previous);
    }

    public static DateTimeOffset Now => Get().Now;

    public static DateTimeOffset UtcNow => Get().UtcNow;

    public static Task SleepAsync(TimeSpan duration, CancellationToken cancellationToken = default)
        => Get().SleepAsync(duration, cancellationToken);

    public static Task SleepAsync(double seconds, CancellationToken cancellationToken = default)
        => Get().SleepAsync(seconds, cancellationToken);

    public static IClock WithTimeZone(TimeZoneInfo timeZone)
        => Get().WithTimeZone(timeZone);

    public static IClock WithTimeZone(string timeZoneId)
        => Get().WithTimeZone(timeZoneId);

    private sealed class ClockScope(IClock? previous) : IDisposable
    {
        private int _disposed;

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) == 0)
            {
                CurrentClock.Value = previous;
            }
        }
    }
}