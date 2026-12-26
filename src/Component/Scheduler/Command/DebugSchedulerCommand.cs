using Orchestra.Component.Console.Attribute;
using Orchestra.Component.Console.Input;
using Orchestra.Component.Console.Output;
using Orchestra.Component.Console.Style;

namespace Orchestra.Component.Scheduler.Command;

[AsCommand("debug:scheduler", "Displays all registered periodic tasks and their next run times")]
public class DebugSchedulerCommand(TaskScheduler scheduler) : Console.Command
{
    public override Task<int> ExecuteAsync(ConsoleInput input, ConsoleOutput output, CancellationToken cancellationToken = default)
    {
        var io = new OrchestraStyle(input, output);
        io.Title("Orchestra Periodic Tasks");

        if (scheduler.Tasks.Count == 0)
        {
            io.Note("No periodic tasks registered.");
            return Task.FromResult(Success);
        }

        var rows = scheduler.Tasks.Select(t => new[]
        {
            t.Name,
            $"Every {t.Interval.TotalSeconds}s",
            t.NextRunUtc.ToString("HH:mm:ss 'UTC'"),
            t.Description
        });

        io.Table(["Task / Message", "Interval", "Next Run", "Description"], rows);
        return Task.FromResult(Success);
    }
}