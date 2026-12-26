using Orchestra.Component.Console;
using Orchestra.Component.Console.Attribute;
using Orchestra.Component.Console.Input;
using Orchestra.Component.Console.Output;

namespace Orchestra.Bridge.EntityFrameworkCore;

[AsCommand("ef:schema:create", "Creates the database schema for all mapped [Entity] classes")]
public class SchemaCreateCommand(OrchestraEntityManager em) : Command
{
    public override async Task<int> ExecuteAsync(ConsoleInput input, ConsoleOutput output, CancellationToken cancellationToken = default)
    {
        var created = await em.Database.EnsureCreatedAsync(cancellationToken);

        if (created)
            output.Success("Database schema created successfully!");
        else
            output.WriteLine("Database schema already exists (no changes needed).");

        return Success;
    }
}