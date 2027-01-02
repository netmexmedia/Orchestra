using Orchestra.Component.Mailer.Event;
using Orchestra.Contracts.Mailer;

namespace Orchestra.Component.Mailer.EventListener;

public sealed class EnvelopeListener(Address? sender = null, IReadOnlyList<Address>? recipients = null)
{
    private readonly Address? _sender = sender;
    private readonly IReadOnlyList<Address>? _recipients = recipients;

    public void OnMessage(MessageEvent @event)
    {
        ArgumentNullException.ThrowIfNull(@event);

        var message = @event.Message;
        var envelope = @event.Envelope;

        if (envelope is null)
        {
            var resolvedSender = _sender
                                 ?? message.ReturnPathAddress
                                 ?? message.SenderAddress
                                 ?? (message.FromAddresses.Count > 0 ? message.FromAddresses[0] : null);

            var resolvedRecipients = _recipients is { Count: > 0 }
                ? _recipients
                : message.ToRecipientAddresses
                    .Concat(message.CcAddresses)
                    .Concat(message.BccAddresses)
                    .Distinct()
                    .ToList();

            if (resolvedSender is not null && resolvedRecipients.Count > 0)
            {
                @event.Envelope = new Envelope(resolvedSender, resolvedRecipients);
            }

            return;
        }

        if (_sender is not null)
        {
            envelope.Sender = _sender;
        }

        if (_recipients is { Count: > 0 })
        {
            envelope.SetRecipients(_recipients);
        }
    }
}