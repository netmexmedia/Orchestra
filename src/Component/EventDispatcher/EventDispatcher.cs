using Orchestra.Contracts.EventDispatcher;

namespace Orchestra.Component.EventDispatcher;

public class EventDispatcher : IEventDispatcher
{
    private readonly Lock _lock = new();
    private readonly Dictionary<Type, List<RegisteredListener>> _listeners = new();
    private readonly Dictionary<Type, RegisteredListener[]> _sortedCache = new();

    internal sealed record RegisteredListener(
        int Priority,
        Func<object, CancellationToken, Task> Callback,
        Delegate OriginalDelegate);

    public virtual void AddListener<TEvent>(Func<TEvent, CancellationToken, Task> listener, int priority = 0)
        where TEvent : class
    {
        ArgumentNullException.ThrowIfNull(listener);
        AddListenerInternal(typeof(TEvent), (e, ct) => listener((TEvent)e, ct), priority, listener);
    }

    public virtual void AddListener<TEvent>(Action<TEvent> listener, int priority = 0)
        where TEvent : class
    {
        ArgumentNullException.ThrowIfNull(listener);
        AddListenerInternal(
            typeof(TEvent),
            (e, _) =>
            {
                listener((TEvent)e);
                return Task.CompletedTask;
            },
            priority,
            listener);
    }

    public virtual void AddRawListener(Type eventType, Func<object, CancellationToken, Task> listener, int priority = 0)
    {
        ArgumentNullException.ThrowIfNull(eventType);
        ArgumentNullException.ThrowIfNull(listener);
        AddListenerInternal(eventType, listener, priority, listener);
    }

    public virtual bool RemoveListener<TEvent>(Func<TEvent, CancellationToken, Task> listener)
        where TEvent : class
    {
        ArgumentNullException.ThrowIfNull(listener);
        return RemoveListenerInternal(typeof(TEvent), listener);
    }

    public virtual bool RemoveListener<TEvent>(Action<TEvent> listener)
        where TEvent : class
    {
        ArgumentNullException.ThrowIfNull(listener);
        return RemoveListenerInternal(typeof(TEvent), listener);
    }

    public virtual bool RemoveRawListener(Type eventType, Delegate listener)
    {
        ArgumentNullException.ThrowIfNull(eventType);
        ArgumentNullException.ThrowIfNull(listener);
        return RemoveListenerInternal(eventType, listener);
    }

    public virtual void AddSubscriber(IEventSubscriber subscriber)
    {
        ArgumentNullException.ThrowIfNull(subscriber);

        var subscriptions = subscriber.GetSubscribedEvents();
        ArgumentNullException.ThrowIfNull(subscriptions);

        lock (_lock)
        {
            foreach (var sub in subscriptions)
            {
                ArgumentNullException.ThrowIfNull(sub);
                AddListenerUnlocked(sub.EventType, sub.Listener, sub.Priority, sub.OriginalDelegate);
            }
        }
    }

    public virtual void RemoveSubscriber(IEventSubscriber subscriber)
    {
        ArgumentNullException.ThrowIfNull(subscriber);

        var subscriptions = subscriber.GetSubscribedEvents();
        ArgumentNullException.ThrowIfNull(subscriptions);

        lock (_lock)
        {
            foreach (var sub in subscriptions)
            {
                ArgumentNullException.ThrowIfNull(sub);
                RemoveListenerUnlocked(sub.EventType, sub.OriginalDelegate);
            }
        }
    }

    public virtual bool HasListeners()
    {
        lock (_lock)
        {
            foreach (var list in _listeners.Values)
            {
                if (list.Count > 0)
                    return true;
            }

            return false;
        }
    }

    public virtual bool HasListeners<TEvent>() where TEvent : class => HasListeners(typeof(TEvent));

    public virtual bool HasListeners(Type eventType)
    {
        ArgumentNullException.ThrowIfNull(eventType);

        lock (_lock)
        {
            return _listeners.TryGetValue(eventType, out var list) && list.Count > 0;
        }
    }

    public virtual IReadOnlyList<Delegate> GetListeners<TEvent>() where TEvent : class
        => GetListeners(typeof(TEvent));

    public virtual IReadOnlyList<Delegate> GetListeners(Type eventType)
    {
        ArgumentNullException.ThrowIfNull(eventType);

        var sorted = GetSortedListeners(eventType);
        if (sorted.Length == 0)
            return [];

        var result = new Delegate[sorted.Length];
        for (var i = 0; i < sorted.Length; i++)
        {
            result[i] = sorted[i].OriginalDelegate;
        }

        return result;
    }

    public virtual IReadOnlyDictionary<Type, IReadOnlyList<Delegate>> GetAllListeners()
    {
        Type[] eventTypes;
        lock (_lock)
        {
            eventTypes = [.. _listeners.Keys];
        }

        var snapshot = new Dictionary<Type, IReadOnlyList<Delegate>>(eventTypes.Length);
        foreach (var eventType in eventTypes)
        {
            var listeners = GetListeners(eventType);
            if (listeners.Count > 0)
            {
                snapshot[eventType] = listeners;
            }
        }

        return snapshot;
    }

    public virtual int? GetListenerPriority<TEvent>(Delegate listener) where TEvent : class
        => GetListenerPriority(typeof(TEvent), listener);

    public virtual int? GetListenerPriority(Type eventType, Delegate listener)
    {
        ArgumentNullException.ThrowIfNull(eventType);
        ArgumentNullException.ThrowIfNull(listener);

        var sorted = GetSortedListeners(eventType);
        for (var i = 0; i < sorted.Length; i++)
        {
            if (sorted[i].OriginalDelegate == listener || sorted[i].Callback == listener)
                return sorted[i].Priority;
        }

        return null;
    }

    public virtual void RemoveListeners(Type eventType)
    {
        ArgumentNullException.ThrowIfNull(eventType);

        lock (_lock)
        {
            _listeners.Remove(eventType);
            _sortedCache.Remove(eventType);
        }
    }

    public virtual async Task<TEvent> DispatchAsync<TEvent>(TEvent @event, CancellationToken cancellationToken = default)
        where TEvent : class
    {
        ArgumentNullException.ThrowIfNull(@event);

        var eventType = @event.GetType();
        var listeners = GetSortedListeners(eventType);

        for (var i = 0; i < listeners.Length; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (@event is IStoppableEvent { IsPropagationStopped: true })
                break;

            await listeners[i].Callback(@event, cancellationToken);
        }

        return @event;
    }

    internal RegisteredListener[] GetSortedListeners(Type eventType)
    {
        lock (_lock)
        {
            if (_sortedCache.TryGetValue(eventType, out var cached))
                return cached;

            if (!_listeners.TryGetValue(eventType, out var raw) || raw.Count == 0)
                return [];

            var sorted = raw
                .OrderByDescending(static l => l.Priority)
                .ToArray();

            _sortedCache[eventType] = sorted;
            return sorted;
        }
    }

    private void AddListenerInternal(
        Type eventType,
        Func<object, CancellationToken, Task> callback,
        int priority,
        Delegate originalDelegate)
    {
        lock (_lock)
        {
            AddListenerUnlocked(eventType, callback, priority, originalDelegate);
        }
    }

    private void AddListenerUnlocked(
        Type eventType,
        Func<object, CancellationToken, Task> callback,
        int priority,
        Delegate originalDelegate)
    {
        if (!_listeners.TryGetValue(eventType, out var list))
        {
            list = [];
            _listeners[eventType] = list;
        }

        list.Add(new RegisteredListener(priority, callback, originalDelegate));
        _sortedCache.Remove(eventType);
    }

    private bool RemoveListenerInternal(Type eventType, Delegate listener)
    {
        lock (_lock)
        {
            return RemoveListenerUnlocked(eventType, listener);
        }
    }

    private bool RemoveListenerUnlocked(Type eventType, Delegate listener)
    {
        if (!_listeners.TryGetValue(eventType, out var list))
            return false;

        var removed = false;
        for (var i = list.Count - 1; i >= 0; i--)
        {
            if (list[i].OriginalDelegate == listener || list[i].Callback == listener)
            {
                list.RemoveAt(i);
                removed = true;
            }
        }

        if (removed)
        {
            if (list.Count == 0)
            {
                _listeners.Remove(eventType);
            }

            _sortedCache.Remove(eventType);
        }

        return removed;
    }
}
