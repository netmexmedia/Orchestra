using Orchestra.Contracts.EventDispatcher;

namespace Orchestra.Component.EventDispatcher;

public sealed class ImmutableEventDispatcher : IEventDispatcher
{
    private readonly EventDispatcher _inner;

    public ImmutableEventDispatcher(EventDispatcher inner)
    {
        ArgumentNullException.ThrowIfNull(inner);
        _inner = inner;
    }

    public Task<TEvent> DispatchAsync<TEvent>(TEvent @event, CancellationToken cancellationToken = default)
        where TEvent : class
        => _inner.DispatchAsync(@event, cancellationToken);

    public bool HasListeners() => _inner.HasListeners();
    public bool HasListeners<TEvent>() where TEvent : class => _inner.HasListeners<TEvent>();
    public bool HasListeners(Type eventType) => _inner.HasListeners(eventType);

    public IReadOnlyList<Delegate> GetListeners<TEvent>() where TEvent : class => _inner.GetListeners<TEvent>();
    public IReadOnlyList<Delegate> GetListeners(Type eventType) => _inner.GetListeners(eventType);
    public IReadOnlyDictionary<Type, IReadOnlyList<Delegate>> GetAllListeners() => _inner.GetAllListeners();

    public int? GetListenerPriority<TEvent>(Delegate listener) where TEvent : class
        => _inner.GetListenerPriority<TEvent>(listener);
    public int? GetListenerPriority(Type eventType, Delegate listener)
        => _inner.GetListenerPriority(eventType, listener);

    public void AddListener<TEvent>(Func<TEvent, CancellationToken, Task> listener, int priority = 0)
        where TEvent : class
        => throw CreateImmutableException();

    public void AddListener<TEvent>(Action<TEvent> listener, int priority = 0)
        where TEvent : class
        => throw CreateImmutableException();

    public void AddRawListener(Type eventType, Func<object, CancellationToken, Task> listener, int priority = 0)
        => throw CreateImmutableException();

    public bool RemoveListener<TEvent>(Func<TEvent, CancellationToken, Task> listener)
        where TEvent : class
        => throw CreateImmutableException();

    public bool RemoveListener<TEvent>(Action<TEvent> listener)
        where TEvent : class
        => throw CreateImmutableException();

    public bool RemoveRawListener(Type eventType, Delegate listener)
        => throw CreateImmutableException();

    public void AddSubscriber(IEventSubscriber subscriber)
        => throw CreateImmutableException();

    public void RemoveSubscriber(IEventSubscriber subscriber)
        => throw CreateImmutableException();

    public void RemoveListeners(Type eventType)
        => throw CreateImmutableException();

    private static InvalidOperationException CreateImmutableException()
        => new("Unmodifiable event dispatchers must not be modified.");
}
