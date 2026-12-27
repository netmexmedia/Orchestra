using Orchestra.Component.Console.Attribute;
using Orchestra.Component.Console.Input;
using Orchestra.Component.Console.Output;
using Orchestra.Component.Messenger;
using Orchestra.Component.Messenger.Transport;

namespace Orchestra.Bundle.MessengerBundle.Command;

[AsCommand("messenger:failed:retry", "Retries one or all failed messages from the dead-letter transport")]
public sealed class MessengerFailedRetryCommand(
    MessageBus bus,
    IFailedMessageTransport failedTransport) : Component.Console.Command
{
    public override void Configure()
    {
        AddArgument("id", required: false, description: "Failed message ID to retry (omit when using --all)");
        AddOption("all", "a", "Retry all failed messages");
    }

    public override async Task<int> ExecuteAsync(ConsoleInput input, ConsoleOutput output, CancellationToken cancellationToken = default)
    {
        var retryAll = input.HasOption("all");
        var id = input.GetArgument(0);

        if (retryAll)
        {
            var all = await failedTransport.AllAsync(cancellationToken);
            if (all.Count == 0)
            {
                output.WriteLine("No failed messages to retry.");
                return Success;
            }

            foreach (var entry in all)
            {
                await bus.RetryFailedAsync(entry.Id, cancellationToken);
                output.Success($"Re-queued failed message {entry.Id} ({entry.Envelope.Message.GetType().Name}).");
            }

            return Success;
        }

        if (string.IsNullOrWhiteSpace(id))
        {
            output.Error("Specify a message ID or pass --all.");
            return Failure;
        }

        if (!await bus.RetryFailedAsync(id, cancellationToken))
        {
            output.Error($"Failed message \"{id}\" was not found.");
            return Failure;
        }

        output.Success($"Re-queued failed message {id}.");
        return Success;
    }
}