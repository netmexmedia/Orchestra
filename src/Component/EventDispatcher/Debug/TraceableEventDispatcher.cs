using System.Diagnostics;
using Orchestra.Contracts.EventDispatcher;

namespace Orchestra.Component.EventDispatcher.Debug;

public sealed class TraceableEventDispatcher : IEventDispatcher
{
    private readonly EventDispatcher _inner;
    private readonly Lock _traceLock = new();
    private readonly List<ListenerTrace> _calledListeners = [];
    private readonly List<Type> _orphanedEvents = [];
    private readonly HashSet<(Type EventType, Delegate Listener)> _invokedSet = [];

    public TraceableEventDispatcher(EventDispatcher inner)
    {
        ArgumentNullException.ThrowIfNull(inner);
        _inner = inner;
    }

    public IReadOnlyList<ListenerTrace> CalledListeners
    {
        get
        {
            lock (_traceLock)
            {
                return [.. _calledListeners];
            }
        }
    }

    public IReadOnlyList<Type> OrphanedEvents
    {
        get
        {
            lock (_traceLock)
            {
                return [.. _orphanedEvents];
            }
        }
    }

    public IReadOnlyList<(Type EventType, Delegate Listener)> NotCalledListeners
    {
        get
        {
            var all = _inner.GetAllListeners();
            lock (_traceLock)
            {
                var notCalled = new List<(Type, Delegate)>();
                foreach (var (eventType, delegates) in all)
                {
                    foreach (var del in delegates)
                    {
                        if (!_invokedSet.Contains((eventType, del)))
                        {
                            notCalled.Add((eventType, del));
                        }
                    }
                }

                return notCalled;
            }
        }
    }

    public async Task<TEvent> DispatchAsync<TEvent>(TEvent @event, CancellationToken cancellationToken = default)
        where TEvent : class
    {
        ArgumentNullException.ThrowIfNull(@event);

        var eventType = @event.GetType();
        var listeners = _inner.GetSortedListeners(eventType);

        if (listeners.Length == 0)
        {
            lock (_traceLock)
            {
                _orphanedEvents.Add(eventType);
            }

            return @event;
        }

        for (var i = 0; i < listeners.Length; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (@event is IStoppableEvent { IsPropagationStopped: true })
                break;

            var listener = listeners[i];
            var startTimestamp = Stopwatch.GetTimestamp();

            await listener.Callback(@event, cancellationToken);

            var elapsed = Stopwatch.GetElapsedTime(startTimestamp);
            var stopped = @event is IStoppableEvent { IsPropagationStopped: true };
            var listenerName = FormatListenerName(listener.OriginalDelegate);

            lock (_traceLock)
            {
                _invokedSet.Add((eventType, listener.OriginalDelegate));
                _calledListeners.Add(new ListenerTrace(
                    eventType,
                    listenerName,
                    listener.Priority,
                    elapsed,
                    stopped));
            }
        }

        return @event;
    }

    public void Reset()
    {
        lock (_traceLock)
        {
            _calledListeners.Clear();
            _orphanedEvents.Clear();
            _invokedSet.Clear();
        }
    }

    private static string FormatListenerName(Delegate del)
    {
        var method = del.Method;
        var declaringType = method.DeclaringType?.Name ?? "Anonymous";
        return $"{declaringType}.{method.Name}";
    }
}
