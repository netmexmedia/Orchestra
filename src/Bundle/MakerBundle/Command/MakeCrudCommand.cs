using Orchestra.Bundle.MakerBundle.Generator;
using Orchestra.Component.Console.Attribute;
using Orchestra.Component.Console.Input;
using Orchestra.Component.Console.Output;

namespace Orchestra.Bundle.MakerBundle.Command;

[AsCommand("make:crud", "Generates a full HTML + JSON CRUD controller and Fluid views for an existing entity")]
public sealed class MakeCrudCommand(MakerOptions options) : Component.Console.Command
{
    public override void Configure()
    {
        AddArgument("entity", required: false, description: "Entity class name (e.g. Product)");
    }

    public override async Task<int> ExecuteAsync(ConsoleInput input, ConsoleOutput output, CancellationToken cancellationToken = default)
    {
        var rawName = MakerHelper.Ask(input, 0, "The class name of the entity to create CRUD for (e.g. Product)", "Product");
        var result = await new CrudGenerator(options).GenerateAsync(rawName, cancellationToken);

        if (!result.Success)
        {
            output.Error(result.Message);
            return Failure;
        }

        foreach (var file in result.CreatedFiles)
            output.Success($"created: {Path.GetRelativePath(Directory.GetCurrentDirectory(), file)}");

        return Success;
    }
}