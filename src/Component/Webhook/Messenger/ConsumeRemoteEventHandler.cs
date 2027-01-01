using System.Reflection;
using Orchestra.Contracts.Messenger;
using Orchestra.Contracts.Webhook;
using Orchestra.Contracts.Webhook.Attribute;

namespace Orchestra.Component.Webhook.Messenger;

[AsMessageHandler]
public sealed class ConsumeRemoteEventHandler(IEnumerable<IRemoteEventConsumer> consumers)
    : IMessageHandler<ConsumeRemoteEventMessage>
{
    private readonly IReadOnlyList<IRemoteEventConsumer> _consumers = consumers?.ToList()
                                                                      ?? throw new ArgumentNullException(nameof(consumers));

    public async Task HandleAsync(ConsumeRemoteEventMessage message, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);

        foreach (var consumer in _consumers)
        {
            if (MatchesType(consumer, message.Type))
            {
                await consumer.ConsumeAsync(message.Event, cancellationToken).ConfigureAwait(false);
            }
        }
    }

    private static bool MatchesType(IRemoteEventConsumer consumer, string type)
    {
        var attributes = consumer.GetType()
            .GetCustomAttributes<AsRemoteEventConsumerAttribute>(inherit: false)
            .ToArray();

        if (attributes.Length == 0)
        {
            return true;
        }

        return attributes.Any(attr => attr.Type.Equals(type, StringComparison.OrdinalIgnoreCase));
    }
}