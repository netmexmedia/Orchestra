# Orchestra.Component.Scheduler

Manages interval-based `RecurringTask` schedules and dispatches due task messages through `IMessageBus`.

## Dependencies
- `Orchestra.Contracts.Messenger`
- `Orchestra.Contracts.Scheduler`
- `Orchestra.Component.Console`

## Basic Usage

```csharp
var scheduler = new TaskScheduler(messageBus);
scheduler.AddTask(new RecurringTask(
    "cleanup:temp",
    TimeSpan.FromMinutes(10),
    () => new CleanupTempFilesMessage(),
    "Removes expired temporary files"));

var dispatchedCount = await scheduler.RunDueTasksAsync();
```

## Key Features & Extension Points
* `RecurringTask`: Tracks `Interval`, `LastRunUtc`, `NextRunUtc`, `IsDue(now)`, and `MarkExecuted(now)`.
* `TaskScheduler`: Evaluates due tasks and dispatches their produced messages onto `IMessageBus`.
* `DebugSchedulerCommand`: Console command (`debug:scheduler`) displaying registered tasks, intervals, and next UTC run times.

## Exceptions (`ISchedulerException`)

| Exception                       | When Thrown                                           |
|---------------------------------|-------------------------------------------------------|
| `InvalidScheduledTaskException` | A scheduled task message type cannot be instantiated. |
