using Orchestra.Component.Console.Attribute;
using Orchestra.Component.Console.Input;
using Orchestra.Component.Console.Output;
using Orchestra.Component.Messenger.Transport;

namespace Orchestra.Bundle.MessengerBundle.Command;

[AsCommand("messenger:failed:remove", "Removes one or all failed messages from the dead-letter transport")]
public sealed class MessengerFailedRemoveCommand(IFailedMessageTransport failedTransport) : Component.Console.Command
{
    public override void Configure()
    {
        AddArgument("id", required: false, description: "Failed message ID to remove (omit when using --all)");
        AddOption("all", "a", "Remove all failed messages");
    }

    public override async Task<int> ExecuteAsync(ConsoleInput input, ConsoleOutput output, CancellationToken cancellationToken = default)
    {
        var removeAll = input.HasOption("all");
        var id = input.GetArgument(0);

        if (removeAll)
        {
            await failedTransport.ClearAsync(cancellationToken);
            output.Success("Cleared all failed messages.");
            return Success;
        }

        if (string.IsNullOrWhiteSpace(id))
        {
            output.Error("Specify a message ID or pass --all.");
            return Failure;
        }

        if (!await failedTransport.RemoveAsync(id, cancellationToken))
        {
            output.Error($"Failed message \"{id}\" was not found.");
            return Failure;
        }

        output.Success($"Removed failed message {id}.");
        return Success;
    }
}