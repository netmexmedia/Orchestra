using Orchestra.Component.Console;

namespace Orchestra.Bridge.EntityFrameworkCore;

[AsCommand("doctrine:schema:drop", "Drops the database schema (requires --force)")]
public class SchemaDropCommand(OrchestraEntityManager em) : Command
{
    public override async Task<int> ExecuteAsync(ConsoleInput input, ConsoleOutput output, CancellationToken cancellationToken = default)
    {
        if (!input.HasOption("force"))
        {
            output.Error("Attention: This operation is destructive. Re-run with --force to drop the database.");
            return Failure;
        }

        var deleted = await em.Database.EnsureDeletedAsync(cancellationToken);

        if (deleted)
            output.Success("Database schema dropped successfully.");
        else
            output.WriteLine("Database did not exist.");

        return Success;
    }
}