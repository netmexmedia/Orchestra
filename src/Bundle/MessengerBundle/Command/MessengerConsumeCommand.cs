using Orchestra.Component.Console.Attribute;
using Orchestra.Component.Console.Input;
using Orchestra.Component.Console.Output;
using Orchestra.Component.Messenger;

namespace Orchestra.Bundle.MessengerBundle.Command;

[AsCommand("messenger:consume", "Consumes queued async messages from the Orchestra message bus")]
public sealed class MessengerConsumeCommand(MessageBus bus) : Component.Console.Command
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