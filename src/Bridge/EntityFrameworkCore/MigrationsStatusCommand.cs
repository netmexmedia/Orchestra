using Orchestra.Component.Console;

namespace Orchestra.Bridge.EntityFrameworkCore;

[AsCommand("doctrine:migrations:status", "Displays the execution status of all migrations")]
public class MigrationsStatusCommand(MigrationExecutor executor) : Command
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