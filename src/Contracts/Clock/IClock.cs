namespace Orchestra.Contracts.Clock;

public interface IClock
{
    DateTimeOffset Now { get; }

    DateTimeOffset UtcNow => Now.ToUniversalTime();

    Task SleepAsync(TimeSpan duration, CancellationToken cancellationToken = default);

    Task SleepAsync(double seconds, CancellationToken cancellationToken = default)
        => SleepAsync(TimeSpan.FromSeconds(seconds), cancellationToken);

    IClock WithTimeZone(TimeZoneInfo timeZone);

    IClock WithTimeZone(string timeZoneId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(timeZoneId);
        return WithTimeZone(TimeZoneInfo.FindSystemTimeZoneById(timeZoneId));
    }
}