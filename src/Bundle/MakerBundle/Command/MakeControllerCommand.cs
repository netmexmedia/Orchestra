using Orchestra.Bundle.MakerBundle.Generator;
using Orchestra.Component.Console.Attribute;
using Orchestra.Component.Console.Input;
using Orchestra.Component.Console.Output;

namespace Orchestra.Bundle.MakerBundle.Command;

[AsCommand("make:controller", "Creates a new Symfony-style AbstractController class")]
public sealed class MakeControllerCommand(MakerOptions options) : Component.Console.Command
{
    public override void Configure()
    {
        AddArgument("name", required: false, description: "Controller class name (e.g. CategoryController)");
    }

    public override async Task<int> ExecuteAsync(ConsoleInput input, ConsoleOutput output, CancellationToken cancellationToken = default)
    {
        var rawName = MakerHelper.Ask(input, 0, "Choose a name for your controller class (e.g. CategoryController)", "CategoryController");
        var result = await new ControllerGenerator(options).GenerateAsync(rawName, cancellationToken);

        if (!result.Success)
        {
            output.Error(result.Message);
            return Failure;
        }

        output.Success(result.Message);
        return Success;
    }
}