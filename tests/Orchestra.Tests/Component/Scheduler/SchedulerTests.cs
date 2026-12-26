using Orchestra.Component.Console.Input;
using Orchestra.Component.Console.Output;
using Orchestra.Component.Messenger;
using Orchestra.Component.Messenger.Handler;
using Orchestra.Component.Scheduler;
using Orchestra.Component.Scheduler.Command;
using Orchestra.Component.Scheduler.Exception;
using TaskScheduler = Orchestra.Component.Scheduler.TaskScheduler;

namespace Orchestra.Tests.Component.Scheduler;

public class SchedulerTests
{
    private sealed record CleanupMessage(string Scope);

    private sealed class BufferedOutput : ConsoleOutput
    {
        public List<string> Lines { get; } = [];
        public override void WriteLine(string message = "") => Lines.Add(message);
    }

    [Fact]
    public async Task RunDueTasksAsync_DispatchesOnlyDueTasks_And_AdvancesNextRunUtc()
    {
        var bus = new MessageBus();
        var dispatched = new List<string>();
        bus.AddHandler(new RegisteredHandler(typeof(CleanupMessage), (m, _) =>
        {
            dispatched.Add(((CleanupMessage)m).Scope);
            return Task.CompletedTask;
        }));

        var baseTime = new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
        var scheduler = new TaskScheduler(bus);
        var task = new RecurringTask(
            "cleanup",
            TimeSpan.FromMinutes(5),
            () => new CleanupMessage("temp"),
            "Cleans temp files",
            firstRunUtc: baseTime.AddMinutes(5));

        scheduler.AddTask(task);

        Assert.Equal(0, await scheduler.RunDueTasksAsync(baseTime.AddMinutes(4)));
        Assert.Empty(dispatched);

        Assert.Equal(1, await scheduler.RunDueTasksAsync(baseTime.AddMinutes(5)));
        Assert.Equal(["temp"], dispatched);
        Assert.Equal(baseTime.AddMinutes(5), task.LastRunUtc);
        Assert.Equal(baseTime.AddMinutes(10), task.NextRunUtc);
    }

    [Fact]
    public async Task DebugSchedulerCommand_PrintsRegisteredTasks_And_ThrowsInvalidScheduledTaskException()
    {
        var scheduler = new TaskScheduler(new MessageBus());
        var cmd = new DebugSchedulerCommand(scheduler);
        var output = new BufferedOutput();

        var emptyResult = await cmd.ExecuteAsync(new ConsoleInput([]), output);
        Assert.Equal(Orchestra.Component.Console.Command.Success, emptyResult);
        Assert.Contains(output.Lines, l => l.Contains("No periodic tasks registered."));

        scheduler.AddTask(new RecurringTask("sync", TimeSpan.FromSeconds(30), () => new CleanupMessage("sync"), "Syncs data"));
        var populatedOutput = new BufferedOutput();
        await cmd.ExecuteAsync(new ConsoleInput([]), populatedOutput);
        Assert.Contains(populatedOutput.Lines, l => l.Contains("sync"));

        var ex = InvalidScheduledTaskException.CannotInstantiate(typeof(CleanupMessage));
        Assert.IsAssignableFrom<ISchedulerException>(ex);
    }
}
