using Orchestra.Bridge.EntityFrameworkCore.Migration;
using Orchestra.Component.Console.Attribute;
using Orchestra.Component.Console.Input;
using Orchestra.Component.Console.Output;

namespace Orchestra.Bridge.EntityFrameworkCore.Command;

[AsCommand("ef:migrations:status", "Displays the execution status of all migrations")]
public class MigrationsStatusCommand(MigrationExecutor executor) : Component.Console.Command
{
    public override async Task<int> ExecuteAsync(ConsoleInput input, ConsoleOutput output, CancellationToken cancellationToken = default)
    {
        var executed = await executor.GetExecutedVersionsAsync(cancellationToken);

        output.WriteLine($"{"Version",-20} {"Status",-14} {"Description"}");
        output.WriteLine(new string('-', 75));

        foreach (var m in executor.AllMigrations)
        {
            var status = executed.Contains(m.Version) ? "Executed" : "Pending";
            output.WriteLine($"{m.Version,-20} {status,-14} {m.Description}");
        }

        return Success;
    }
}