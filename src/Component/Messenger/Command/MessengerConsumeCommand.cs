using Orchestra.Component.Console;

namespace Orchestra.Component.Messenger.Command;

[AsCommand("messenger:consume", "Consumes queued async messages from the Orchestra message bus")]
public class MessengerConsumeCommand(MessageBus bus) : Console.Command
{
    public override async Task<int> ExecuteAsync(ConsoleInput input, ConsoleOutput output, CancellationToken cancellationToken = default)
    {
        var limitArg = input.GetArgument(0);
        int? limit = int.TryParse(limitArg, out var parsed) ? parsed : null;

        output.WriteLine("Consuming messages... Press Ctrl+C to stop.");
        var count = await bus.ConsumeAsync(limit, cancellationToken);
        output.Success($"Processed {count} message(s).");

        return Success;
    }
}