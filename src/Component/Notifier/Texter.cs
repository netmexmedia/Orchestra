using Orchestra.Component.Notifier.Event;
using Orchestra.Component.Notifier.Exception;
using Orchestra.Contracts.EventDispatcher;
using Orchestra.Contracts.Notifier;

namespace Orchestra.Component.Notifier;

public class Texter(ITransport transport, IEventDispatcher? eventDispatcher = null) : ITexter
{
    private readonly ITransport _transport = transport ?? throw new ArgumentNullException(nameof(transport));

    public async Task<SentMessage?> SendAsync(IMessage message, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);

        if (message is not (SmsMessage or PushMessage))
            throw new UnsupportedMessageTypeException(message);

        if (eventDispatcher is not null)
        {
            var messageEvent = new MessageEvent(message);
            await eventDispatcher.DispatchAsync(messageEvent, cancellationToken);
            if (messageEvent.IsRejected)
                return null;
        }

        try
        {
            var sent = await _transport.SendAsync(message, cancellationToken);
            if (sent is not null && eventDispatcher is not null)
            {
                await eventDispatcher.DispatchAsync(new SentMessageEvent(sent), cancellationToken);
            }
            return sent;
        }
        catch (System.Exception ex)
        {
            if (eventDispatcher is not null)
            {
                await eventDispatcher.DispatchAsync(new FailedMessageEvent(message, ex), cancellationToken);
            }
            throw;
        }
    }
}