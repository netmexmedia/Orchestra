using Orchestra.Contracts.EventDispatcher;

namespace Orchestra.Component.EventDispatcher;

public class EventDispatcher : IEventDispatcher
{
    private readonly Dictionary<Type, List<RegisteredListener>> _listeners = new();
    private readonly Dictionary<Type, List<RegisteredListener>> _sortedCache = new();

    private record RegisteredListener(int Priority, Func<object, CancellationToken, Task> Callback);

    public void AddListener<TEvent>(Func<TEvent, CancellationToken, Task> listener, int priority = 0)
        where TEvent : class
    {
        ArgumentNullException.ThrowIfNull(listener);
        AddRawListener(typeof(TEvent), (e, ct) => listener((TEvent)e, ct), priority);
    }

    public void AddListener<TEvent>(Action<TEvent> listener, int priority = 0)
        where TEvent : class
    {
        ArgumentNullException.ThrowIfNull(listener);
        AddRawListener(typeof(TEvent), (e, _) =>
        {
            listener((TEvent)e);
            return Task.CompletedTask;
        }, priority);
    }

    public void AddRawListener(Type eventType, Func<object, CancellationToken, Task> listener, int priority = 0)
    {
        ArgumentNullException.ThrowIfNull(eventType);
        ArgumentNullException.ThrowIfNull(listener);

        if (!_listeners.TryGetValue(eventType, out var list))
        {
            list = [];
            _listeners[eventType] = list;
        }

        list.Add(new RegisteredListener(priority, listener));
        _sortedCache.Remove(eventType);
    }

    public void AddSubscriber(IEventSubscriber subscriber)
    {
        ArgumentNullException.ThrowIfNull(subscriber);

        foreach (var sub in subscriber.GetSubscribedEvents())
        {
            AddRawListener(sub.EventType, sub.Listener, sub.Priority);
        }
    }

    public bool HasListeners<TEvent>() where TEvent : class => HasListeners(typeof(TEvent));

    public bool HasListeners(Type eventType)
        => _listeners.TryGetValue(eventType, out var list) && list.Count > 0;

    public void RemoveListeners(Type eventType)
    {
        _listeners.Remove(eventType);
        _sortedCache.Remove(eventType);
    }

    public async Task<TEvent> DispatchAsync<TEvent>(TEvent @event, CancellationToken cancellationToken = default)
        where TEvent : class
    {
        ArgumentNullException.ThrowIfNull(@event);

        var eventType = @event.GetType();
        var listeners = GetSortedListeners(eventType);

        foreach (var listener in listeners)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (@event is IStoppableEvent { IsPropagationStopped: true })
                break;

            await listener.Callback(@event, cancellationToken);
        }

        return @event;
    }

    private IReadOnlyList<RegisteredListener> GetSortedListeners(Type eventType)
    {
        if (_sortedCache.TryGetValue(eventType, out var cached))
            return cached;

        if (!_listeners.TryGetValue(eventType, out var raw))
            return [];

        var sorted = raw.OrderByDescending(l => l.Priority).ToList();
        _sortedCache[eventType] = sorted;
        return sorted;
    }
}
