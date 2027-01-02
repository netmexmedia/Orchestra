namespace Orchestra.Contracts.Scheduler;

public interface IScheduler
{
    IReadOnlyList<string> ScheduleNames { get; }

    ValueTask<int> RunDueMessagesAsync(string? scheduleName = null, CancellationToken cancellationToken = default);
}