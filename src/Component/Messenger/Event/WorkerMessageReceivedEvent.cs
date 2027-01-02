using Orchestra.Contracts.Messenger;

namespace Orchestra.Component.Messenger.Event;

public sealed class WorkerMessageReceivedEvent(Envelope envelope, string receiverName) : Contracts.EventDispatcher.Event
{
    public Envelope Envelope { get; set; } = envelope ?? throw new ArgumentNullException(nameof(envelope));
    public string ReceiverName { get; } = receiverName;
    public bool ShouldHandle { get; set; } = true;
}