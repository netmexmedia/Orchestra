using Orchestra.Contracts.Clock;

namespace Orchestra.Component.Clock;

public class MockClock(DateTimeOffset? initialTime = null) : IClock
{
    public DateTimeOffset Now { get; private set; } = initialTime ?? DateTimeOffset.UtcNow;

    public void Advance(TimeSpan duration) => Now = Now.Add(duration);

    public void SetTime(DateTimeOffset time) => Now = time;

    public Task SleepAsync(TimeSpan duration, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Advance(duration);
        return Task.CompletedTask;
    }
}