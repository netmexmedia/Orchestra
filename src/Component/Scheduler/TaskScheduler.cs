using Orchestra.Contracts.Messenger;

namespace Orchestra.Component.Scheduler;

public class TaskScheduler(IMessageBus bus)
{
    private readonly IMessageBus _bus = bus ?? throw new ArgumentNullException(nameof(bus));
    private readonly Lock _lock = new();
    private readonly List<RecurringTask> _tasks = [];

    public IReadOnlyList<RecurringTask> Tasks
    {
        get
        {
            lock (_lock)
            {
                return _tasks.ToArray();
            }
        }
    }

    public void AddTask(RecurringTask task)
    {
        ArgumentNullException.ThrowIfNull(task);
        lock (_lock)
        {
            _tasks.Add(task);
        }
    }

    public Task<int> RunDueTasksAsync(CancellationToken cancellationToken = default)
        => RunDueTasksAsync(DateTimeOffset.UtcNow, cancellationToken);

    public async Task<int> RunDueTasksAsync(DateTimeOffset now, CancellationToken cancellationToken = default)
    {
        List<RecurringTask> due;
        lock (_lock)
        {
            due = _tasks.Where(t => t.IsDue(now)).ToList();
        }

        var dispatched = 0;
        foreach (var task in due)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var message = task.MessageFactory();
            await _bus.DispatchAsync(message, cancellationToken);
            task.MarkExecuted(now);
            dispatched++;
        }

        return dispatched;
    }
}