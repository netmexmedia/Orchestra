namespace Orchestra.Component.EventDispatcher;

public sealed record EventSubscription
{
    public Type EventType { get; }
    public Func<object, CancellationToken, Task> Listener { get; }
    public int Priority { get; }
    internal Delegate OriginalDelegate { get; }

    public EventSubscription(
        Type eventType,
        Func<object, CancellationToken, Task> listener,
        int priority = 0)
        : this(eventType, listener, priority, listener)
    {
    }

    private EventSubscription(
        Type eventType,
        Func<object, CancellationToken, Task> listener,
        int priority,
        Delegate originalDelegate)
    {
        ArgumentNullException.ThrowIfNull(eventType);
        ArgumentNullException.ThrowIfNull(listener);
        ArgumentNullException.ThrowIfNull(originalDelegate);

        EventType = eventType;
        Listener = listener;
        Priority = priority;
        OriginalDelegate = originalDelegate;
    }

    public static EventSubscription For<TEvent>(Func<TEvent, CancellationToken, Task> handler, int priority = 0)
        where TEvent : class
    {
        ArgumentNullException.ThrowIfNull(handler);
        return new EventSubscription(
            typeof(TEvent),
            (e, ct) => handler((TEvent)e, ct),
            priority,
            handler);
    }

    public static EventSubscription For<TEvent>(Action<TEvent> handler, int priority = 0)
        where TEvent : class
    {
        ArgumentNullException.ThrowIfNull(handler);
        return new EventSubscription(
            typeof(TEvent),
            (e, _) =>
            {
                handler((TEvent)e);
                return Task.CompletedTask;
            },
            priority,
            handler);
    }
}