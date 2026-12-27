using Orchestra.Bridge.EntityFrameworkCore.Migration;
using Orchestra.Component.Console.Attribute;
using Orchestra.Component.Console.Input;
using Orchestra.Component.Console.Output;

namespace Orchestra.Bridge.EntityFrameworkCore.Command;

[AsCommand("ef:migrations:rollback", "Rolls back the most recently executed migration")]
public class MigrationsRollbackCommand(MigrationExecutor executor) : Component.Console.Command
{
    public override async Task<int> ExecuteAsync(ConsoleInput input, ConsoleOutput output, CancellationToken cancellationToken = default)
    {
        var rolledBack = await executor.RollbackLastAsync(cancellationToken);

        if (rolledBack is null)
        {
            output.WriteLine("No executed migrations to roll back.");
            return Success;
        }

        output.Success($"Rolled back migration {rolledBack.Version}");
        return Success;
    }
}