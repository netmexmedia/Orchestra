using Orchestra.Component.Mailer.Event;
using Orchestra.Component.Mailer.Exception;
using Orchestra.Contracts.EventDispatcher;
using Orchestra.Contracts.Mailer;

namespace Orchestra.Component.Mailer;

public sealed class Mailer(
    ITransport transport,
    IEventDispatcher? eventDispatcher = null) : IMailer
{
    private readonly ITransport _transport = transport ?? throw new ArgumentNullException(nameof(transport));

    public async Task SendAsync(
        Email email,
        Envelope? envelope = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(email);

        var messageEvent = new MessageEvent(email, envelope);
        if (eventDispatcher is not null)
        {
            await eventDispatcher.DispatchAsync(messageEvent, cancellationToken).ConfigureAwait(false);
        }

        if (messageEvent.IsRejected)
        {
            throw new LogicException(messageEvent.RejectionReason ?? "Message dispatch was rejected by a listener.");
        }

        try
        {
            var sentMessage = await _transport
                .SendAsync(messageEvent.Message, messageEvent.Envelope, cancellationToken)
                .ConfigureAwait(false);

            if (sentMessage is not null && eventDispatcher is not null)
            {
                await eventDispatcher
                    .DispatchAsync(new SentMessageEvent(sentMessage), cancellationToken)
                    .ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (System.Exception ex)
        {
            if (eventDispatcher is not null)
            {
                var failedEvent = new FailedMessageEvent(messageEvent.Message, ex);
                await eventDispatcher
                    .DispatchAsync(failedEvent, cancellationToken)
                    .ConfigureAwait(false);
            }

            throw;
        }
    }
}
