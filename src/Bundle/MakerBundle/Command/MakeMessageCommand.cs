using Orchestra.Bundle.MakerBundle.Generator;
using Orchestra.Component.Console.Attribute;
using Orchestra.Component.Console.Input;
using Orchestra.Component.Console.Output;

namespace Orchestra.Bundle.MakerBundle.Command;

[AsCommand("make:message", "Creates a new Messenger message record and [AsMessageHandler] class")]
public sealed class MakeMessageCommand(MakerOptions options) : Component.Console.Command
{
    public override void Configure()
    {
        AddArgument("name", required: false, description: "Message class name (e.g. SendWelcomeEmail)");
        AddOption("sync", "s", "Handle the message synchronously instead of queueing async");
    }

    public override async Task<int> ExecuteAsync(ConsoleInput input, ConsoleOutput output, CancellationToken cancellationToken = default)
    {
        var rawName = MakerHelper.Ask(input, 0, "The class name of the message (e.g. SendWelcomeEmail)", "SendWelcomeEmail");
        var isAsync = !input.HasOption("sync");

        var result = await new MessageGenerator(options).GenerateAsync(rawName, isAsync, cancellationToken);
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