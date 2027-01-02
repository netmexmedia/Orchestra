using System.Globalization;
using Orchestra.Component.Console.Attribute;
using Orchestra.Component.Console.Style;
using Orchestra.Contracts.Console;

namespace Orchestra.Component.Scheduler.Command;

[AsCommand(SchedulerConstants.DebugCommandName, SchedulerConstants.DebugCommandDescription)]
public sealed class DebugSchedulerCommand(TaskScheduler scheduler) : Console.Command
{
    public override Task<int> ExecuteAsync(IInput input, IOutput output, CancellationToken cancellationToken = default)
    {
        var io = new OrchestraStyle(input, output);
        io.Title("Orchestra Periodic Tasks");

        var tasks = scheduler.Tasks;
        if (tasks.Count == 0)
        {
            io.Note("No periodic tasks registered.");
            return Task.FromResult(Success);
        }

        var rows = tasks.Select(t => new[]
        {
            t.Name,
            $"Every {t.Interval.TotalSeconds.ToString("0.##", CultureInfo.InvariantCulture)}s",
            t.NextRunUtc.ToString("HH:mm:ss 'UTC'", CultureInfo.InvariantCulture),
            t.Description
        });

        io.Table(["Task / Message", "Interval", "Next Run", "Description"], rows);
        return Task.FromResult(Success);
    }
}