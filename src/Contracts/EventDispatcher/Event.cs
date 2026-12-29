namespace Orchestra.Contracts.EventDispatcher;

public abstract class Event : IStoppableEvent
{
    public bool IsPropagationStopped { get; private set; }

    public void StopPropagation() => IsPropagationStopped = true;
}