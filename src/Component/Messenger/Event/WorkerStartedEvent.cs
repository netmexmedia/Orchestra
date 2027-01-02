namespace Orchestra.Component.Messenger.Event;

public sealed class WorkerStartedEvent(Worker worker) : Contracts.EventDispatcher.Event
{
    public Worker Worker { get; } = worker ?? throw new ArgumentNullException(nameof(worker));
}