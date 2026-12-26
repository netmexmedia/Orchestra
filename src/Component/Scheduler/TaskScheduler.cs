using Orchestra.Contracts.Messenger;

namespace Orchestra.Component.Scheduler;

public class TaskScheduler(IMessageBus bus)
{
    private readonly List<RecurringTask> _tasks = [];

    public IReadOnlyList<RecurringTask> Tasks => _tasks;

    public void AddTask(RecurringTask task)
    {
        ArgumentNullException.ThrowIfNull(task);
        _tasks.Add(task);
    }

    public Task<int> RunDueTasksAsync(CancellationToken cancellationToken = default)
        => RunDueTasksAsync(DateTimeOffset.UtcNow, cancellationToken);

    public async Task<int> RunDueTasksAsync(DateTimeOffset now, CancellationToken cancellationToken = default)
    {
        var dispatched = 0;

        foreach (var task in _tasks.Where(t => t.IsDue(now)))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var message = task.MessageFactory();
            await bus.DispatchAsync((dynamic)message, cancellationToken);
            task.MarkExecuted(now);
            dispatched++;
        }

        return dispatched;
    }
}