using Orchestra.Component.Messenger.Event;
using Orchestra.Component.Messenger.Transport;
using Orchestra.Contracts.EventDispatcher;
using Orchestra.Contracts.Messenger;
using Orchestra.Contracts.Messenger.Stamp;

namespace Orchestra.Component.Messenger.Middleware;

public sealed class SendMessageMiddleware(
    ISenderLocator sendersLocator,
    IEventDispatcher? eventDispatcher = null,
    bool allowNoSenders = true) : IMiddleware
{
    private readonly ISenderLocator _sendersLocator = sendersLocator ?? throw new ArgumentNullException(nameof(sendersLocator));

    public async Task<Envelope> HandleAsync(Envelope envelope, MiddlewareNext next, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(envelope);
        ArgumentNullException.ThrowIfNull(next);

        if (envelope.Has<ReceivedStamp>())
            return await next(envelope, cancellationToken);

        var senders = _sendersLocator.GetSenders(envelope);
        if (senders.Count == 0)
        {
            if (!allowNoSenders)
                throw new InvalidOperationException($"No sender configured for message \"{envelope.Message.GetType().FullName}\".");

            return await next(envelope, cancellationToken);
        }

        if (eventDispatcher is not null)
        {
            var evt = new SendMessageToTransportsEvent(envelope, senders);
            await eventDispatcher.DispatchAsync(evt, cancellationToken: cancellationToken);
            envelope = evt.Envelope;
        }

        var current = envelope;
        foreach (var (alias, sender) in senders)
        {
            cancellationToken.ThrowIfCancellationRequested();
            current = await sender.SendAsync(current.With(new SentStamp(alias, alias)), cancellationToken);
        }

        return current;
    }
}