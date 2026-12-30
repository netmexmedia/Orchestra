using Orchestra.Contracts.Messenger;

namespace Orchestra.Component.Messenger.Event;

public sealed class WorkerMessageFailedEvent(
    Envelope envelope,
    string receiverName,
    System.Exception exception,
    bool willRetry = false) : Contracts.EventDispatcher.Event
{
    public Envelope Envelope { get; private set; } = envelope ?? throw new ArgumentNullException(nameof(envelope));
    public string ReceiverName { get; } = receiverName;
    public System.Exception Exception { get; } = exception ?? throw new ArgumentNullException(nameof(exception));
    public bool WillRetry { get; set; } = willRetry;

    public void AddStamps(params IStamp[] stamps)
        => Envelope = Envelope.With(stamps);
}