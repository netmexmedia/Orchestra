using Orchestra.Bundle.MakerBundle.Generator;
using Orchestra.Component.Console.Attribute;
using Orchestra.Component.Console.Input;
using Orchestra.Component.Console.Output;

namespace Orchestra.Bundle.MakerBundle.Command;

[AsCommand("make:validator", "Creates a custom DataAnnotations ValidationAttribute class")]
public sealed class MakeValidatorCommand(MakerOptions options) : Component.Console.Command
{
    public override void Configure()
    {
        AddArgument("name", required: false, description: "Validator attribute name (e.g. UniqueEmail)");
    }

    public override async Task<int> ExecuteAsync(ConsoleInput input, ConsoleOutput output, CancellationToken cancellationToken = default)
    {
        var rawName = MakerHelper.Ask(input, 0, "The name of the validator attribute (e.g. UniqueEmail)", "UniqueEmail");
        var result = await new ValidatorGenerator(options).GenerateAsync(rawName, cancellationToken);

        if (!result.Success)
        {
            output.Error(result.Message);
            return Failure;
        }

        output.Success(result.Message);
        return Success;
    }
}