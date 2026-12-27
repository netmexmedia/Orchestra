using Orchestra.Bundle.MakerBundle.Generator;
using Orchestra.Component.Console.Attribute;
using Orchestra.Component.Console.Input;
using Orchestra.Component.Console.Output;

namespace Orchestra.Bundle.MakerBundle.Command;

[AsCommand("make:voter", "Creates a new Symfony-style security Voter<TSubject> class")]
public sealed class MakeVoterCommand(MakerOptions options) : Component.Console.Command
{
    public override void Configure()
    {
        AddArgument("name", required: false, description: "Voter name (e.g. PostVoter)");
        AddArgument("subject", required: false, description: "Optional subject entity type (e.g. Post)");
    }

    public override async Task<int> ExecuteAsync(ConsoleInput input, ConsoleOutput output, CancellationToken cancellationToken = default)
    {
        var rawName = MakerHelper.Ask(input, 0, "The name of the security voter class (e.g. PostVoter)", "PostVoter");
        var subject = input.GetArgument(1);

        var result = await new VoterGenerator(options).GenerateAsync(rawName, subject, cancellationToken);
        if (!result.Success)
        {
            output.Error(result.Message);
            return Failure;
        }

        output.Success(result.Message);
        return Success;
    }
}