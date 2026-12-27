using Orchestra.Bundle.MakerBundle.Generator;
using Orchestra.Component.Console.Attribute;
using Orchestra.Component.Console.Input;
using Orchestra.Component.Console.Output;

namespace Orchestra.Bundle.MakerBundle.Command;

[AsCommand("make:authenticator", "Creates a new custom IAuthenticator class")]
public sealed class MakeAuthenticatorCommand(MakerOptions options) : Component.Console.Command
{
    public override void Configure()
    {
        AddArgument("name", required: false, description: "Authenticator class name (e.g. ApiKeyAuthenticator)");
    }

    public override async Task<int> ExecuteAsync(ConsoleInput input, ConsoleOutput output, CancellationToken cancellationToken = default)
    {
        var rawName = MakerHelper.Ask(input, 0, "The class name of the authenticator (e.g. ApiKeyAuthenticator)", "ApiKeyAuthenticator");
        var result = await new AuthenticatorGenerator(options).GenerateAsync(rawName, cancellationToken);

        if (!result.Success)
        {
            output.Error(result.Message);
            return Failure;
        }

        output.Success(result.Message);
        return Success;
    }
}