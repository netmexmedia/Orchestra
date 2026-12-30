namespace Orchestra.Component.Messenger.Event;

public sealed class WorkerRunningEvent(Worker worker, bool isWorkerIdle) : Contracts.EventDispatcher.Event
{
    public Worker Worker { get; } = worker ?? throw new ArgumentNullException(nameof(worker));
    public bool IsWorkerIdle { get; } = isWorkerIdle;
}