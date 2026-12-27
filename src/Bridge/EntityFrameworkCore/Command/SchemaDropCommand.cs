using System.Data;
using Microsoft.EntityFrameworkCore;
using Orchestra.Component.Console.Attribute;
using Orchestra.Component.Console.Input;
using Orchestra.Component.Console.Output;

namespace Orchestra.Bridge.EntityFrameworkCore.Command;

[AsCommand("ef:schema:drop", "Drops the database schema (requires --force)")]
public class SchemaDropCommand(OrchestraEntityManager em) : Component.Console.Command
{
    public override void Configure()
    {
        AddOption("force", "f", "Force dropping the database schema");
    }

    public override async Task<int> ExecuteAsync(ConsoleInput input, ConsoleOutput output, CancellationToken cancellationToken = default)
    {
        if (!input.HasOption("force"))
        {
            output.Error("Attention: This operation is destructive. Re-run with --force to drop the database.");
            return Failure;
        }

        em.ChangeTracker.Clear();
        var conn = em.Database.GetDbConnection();
        if (conn.State != ConnectionState.Closed)
            await conn.CloseAsync();
        await em.Database.CloseConnectionAsync();

        var deleted = await em.Database.EnsureDeletedAsync(cancellationToken);

        if (deleted)
            output.Success("Database schema dropped successfully.");
        else
            output.WriteLine("Database did not exist.");

        return Success;
    }
}