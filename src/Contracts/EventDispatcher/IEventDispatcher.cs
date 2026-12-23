namespace Orchestra.Contracts.EventDispatcher;

public interface IEventDispatcher
{
    Task<TEvent> DispatchAsync<TEvent>(TEvent @event, CancellationToken cancellationToken = default) 
        where TEvent : class;
}