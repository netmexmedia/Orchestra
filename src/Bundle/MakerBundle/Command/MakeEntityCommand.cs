using Orchestra.Bundle.MakerBundle.Generator;
using Orchestra.Component.Console.Attribute;
using Orchestra.Component.Console.Input;
using Orchestra.Component.Console.Output;

namespace Orchestra.Bundle.MakerBundle.Command;

[AsCommand("make:entity", "Creates an EntityFramework-style [Entity] class and EntityRepository")]
public sealed class MakeEntityCommand(MakerOptions options) : Component.Console.Command
{
    public override void Configure()
    {
        AddArgument("name", required: false, description: "Entity class name (e.g. Product)");
        AddOption("no-interaction", "n", "Do not ask interactive property prompts");
    }

    public override async Task<int> ExecuteAsync(ConsoleInput input, ConsoleOutput output, CancellationToken cancellationToken = default)
    {
        var rawName = MakerHelper.Ask(input, 0, "Class name of the entity to create (e.g. Product)", "Product");
        var props = new List<PropertyDefinition>();

        if (!input.HasOption("no-interaction"))
        {
            while (true)
            {
                var fieldName = MakerHelper.Ask(input, -1, "New property name (press <return> to stop adding fields)", string.Empty);
                if (string.IsNullOrWhiteSpace(fieldName))
                    break;

                var fieldType = MakerHelper.Ask(input, -1, "Field type [string, int, decimal, bool, DateTime]", "string");
                var isRequired = MakerHelper.Ask(input, -1, "Required? [yes/no]", "yes")
                    .StartsWith("y", StringComparison.OrdinalIgnoreCase);

                props.Add(new PropertyDefinition(MakerHelper.ToPascalCase(fieldName), fieldType, isRequired));
            }
        }

        var result = await new EntityGenerator(options).GenerateAsync(rawName, props, generateRepository: true, cancellationToken);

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
