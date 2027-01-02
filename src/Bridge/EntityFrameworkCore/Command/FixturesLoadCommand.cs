using Orchestra.Bridge.EntityFrameworkCore.Fixture;
using Orchestra.Component.Console.Attribute;
using Orchestra.Component.Console.Input;
using Orchestra.Component.Console.Output;

namespace Orchestra.Bridge.EntityFrameworkCore.Command;

[AsCommand("ef:fixtures:load", "Loads data fixtures into your database (use --purge to clear tables first)")]
public class FixturesLoadCommand(FixtureLoader loader) : Component.Console.Command
{
    public override void Configure()
    {
        AddOption("purge", "p", "Purge database tables before loading fixtures");
    }

    public override async Task<int> ExecuteAsync(ConsoleInput input, ConsoleOutput output, CancellationToken cancellationToken = default)
    {
        var purge = input.HasOption("purge");

        if (purge)
            output.WriteLine("Purging database tables...");

        var loaded = await loader.LoadAllAsync(purge, cancellationToken);

        if (loaded.Count == 0)
        {
            output.WriteLine("No IFixture classes found.");
            return Success;
        }

        foreach (var fixture in loaded)
        {
            output.Success($"Loaded {fixture.GetType().Name}");
        }

        return Success;
    }
}