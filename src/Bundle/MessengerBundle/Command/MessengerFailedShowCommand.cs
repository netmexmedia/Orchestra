using Orchestra.Component.Console.Input;
using Orchestra.Component.Console.Output;
using Orchestra.Component.Messenger.Transport;
using Orchestra.Contracts.Console.Attribute;

namespace Orchestra.Bundle.MessengerBundle.Command;

[AsCommand("messenger:failed:show", "Displays failed messages waiting in the dead-letter transport")]
public sealed class MessengerFailedShowCommand(IFailedMessageTransport failedTransport) : Component.Console.Command
{
    public override void Configure()
    {
        AddArgument("id", required: false, description: "Optional failed message ID to inspect in detail");
    }

    public override async Task<int> ExecuteAsync(ConsoleInput input, ConsoleOutput output, CancellationToken cancellationToken = default)
    {
        var id = input.GetArgument(0);

        if (!string.IsNullOrWhiteSpace(id))
        {
            var entry = await failedTransport.FindAsync(id, cancellationToken);
            if (entry is null)
            {
                output.Error($"Failed message \"{id}\" was not found.");
                return Failure;
            }

            output.WriteLine($"ID:          {entry.Id}");
            output.WriteLine($"Message:     {entry.Envelope.Message.GetType().FullName}");
            output.WriteLine($"Failed At:   {entry.FailedAt:O}");
            output.WriteLine($"Error:       {entry.FailureReason}");
            output.WriteLine($"Stamps:      {string.Join(", ", entry.Envelope.Stamps.Select(s => s.GetType().Name))}");
            return Success;
        }

        var all = await failedTransport.AllAsync(cancellationToken);
        if (all.Count == 0)
        {
            output.WriteLine("No failed messages found.");
            return Success;
        }

        output.WriteLine($"{"ID",-16} {"Message Type",-36} {"Failed At",-24} {"Error"}");
        output.WriteLine(new string('-', 110));

        foreach (var item in all)
        {
            output.WriteLine($"{item.Id,-16} {item.Envelope.Message.GetType().Name,-36} {item.FailedAt:yyyy-MM-dd HH:mm:ss} UTC  {item.FailureReason}");
        }

        return Success;
    }
}
