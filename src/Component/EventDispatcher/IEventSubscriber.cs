namespace Orchestra.Component.EventDispatcher;

public interface IEventSubscriber
{
    IEnumerable<EventSubscription> GetSubscribedEvents();
}

// TODO: Might wana put this into its own file
public record EventSubscription(
    Type EventType,
    Func<object, CancellationToken, Task> Listener,
    int Priority = 0
)
{
    public static EventSubscription For<TEvent>(Func<TEvent, CancellationToken, Task> handler, int priority = 0)
        where TEvent : class
        => new(typeof(TEvent), (e, ct) => handler((TEvent)e, ct), priority);

    public static EventSubscription For<TEvent>(Action<TEvent> handler, int priority = 0)
        where TEvent : class
        => new(typeof(TEvent), (e, _) => { handler((TEvent)e); return Task.CompletedTask; }, priority);
}