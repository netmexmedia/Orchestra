using Orchestra.Contracts.Messenger;

namespace Orchestra.Component.Messenger.Event;

public sealed class WorkerMessageHandledEvent(Envelope envelope, string receiverName) : Contracts.EventDispatcher.Event
{
    public Envelope Envelope { get; } = envelope ?? throw new ArgumentNullException(nameof(envelope));
    public string ReceiverName { get; } = receiverName;
}