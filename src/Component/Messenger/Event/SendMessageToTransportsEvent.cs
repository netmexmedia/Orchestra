using Orchestra.Component.Messenger.Transport;
using Orchestra.Contracts.Messenger;

namespace Orchestra.Component.Messenger.Event;

public sealed class SendMessageToTransportsEvent(
    Envelope envelope,
    IReadOnlyDictionary<string, ISender> senders) : Contracts.EventDispatcher.Event
{
    public Envelope Envelope { get; set; } = envelope ?? throw new ArgumentNullException(nameof(envelope));
    public IReadOnlyDictionary<string, ISender> Senders { get; } = senders ?? throw new ArgumentNullException(nameof(senders));
}