using Orchestra.Component.Console;

namespace Orchestra.Bridge.EntityFrameworkCore;

[AsCommand("doctrine:migrations:migrate", "Executes all pending database migrations")]
public class MigrationsMigrateCommand(MigrationExecutor executor) : Command
{
    public override async Task<int> ExecuteAsync(ConsoleInput input, ConsoleOutput output, CancellationToken cancellationToken = default)
    {
        var ran = await executor.MigrateAsync(cancellationToken);

        if (ran.Count == 0)
        {
            output.WriteLine("Already at the latest version (no pending migrations).");
            return Success;
        }

        foreach (var m in ran)
        {
            output.Success($"Migrated {m.Version}: {m.Description}");
        }

        return Success;
    }
}