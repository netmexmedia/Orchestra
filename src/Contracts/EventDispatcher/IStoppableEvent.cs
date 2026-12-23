namespace Orchestra.Contracts.EventDispatcher;

public interface IStoppableEvent
{
    bool IsPropagationStopped { get; }
}