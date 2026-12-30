using Orchestra.Contracts.Messenger;
using Orchestra.Contracts.Messenger.Stamp;

namespace Orchestra.Component.Messenger.Handler;

public sealed class HandlersLocator : IHandlersLocator
{
    private readonly Lock _lock = new();
    private readonly Dictionary<Type, List<RegisteredHandler>> _handlers = new();

    public HandlersLocator(IEnumerable<RegisteredHandler>? handlers = null)
    {
        if (handlers is not null)
        {
            foreach (var handler in handlers)
            {
                Add(handler);
            }
        }
    }

    public void Add(RegisteredHandler handler)
    {
        ArgumentNullException.ThrowIfNull(handler);

        lock (_lock)
        {
            if (!_handlers.TryGetValue(handler.MessageType, out var list))
            {
                list = [];
                _handlers[handler.MessageType] = list;
            }

            list.Add(handler);
            _handlers[handler.MessageType] = list.OrderByDescending(h => h.Priority).ToList();
        }
    }

    public IReadOnlyList<RegisteredHandler> GetHandlers(Envelope envelope)
    {
        ArgumentNullException.ThrowIfNull(envelope);

        var messageType = envelope.Message.GetType();
        var busName = envelope.Last<BusNameStamp>()?.BusName;
        var receivedFrom = envelope.Last<ReceivedStamp>()?.TransportName;

        List<RegisteredHandler> candidates = [];
        lock (_lock)
        {
            foreach (var (registeredType, list) in _handlers)
            {
                if (registeredType == messageType || registeredType.IsAssignableFrom(messageType))
                {
                    candidates.AddRange(list);
                }
            }
        }

        if (candidates.Count == 0)
            return [];

        return candidates
            .Where(h => h.Bus is null || string.Equals(h.Bus, busName, StringComparison.Ordinal))
            .Where(h => h.FromTransport is null || string.Equals(h.FromTransport, receivedFrom, StringComparison.Ordinal))
            .OrderByDescending(h => h.Priority)
            .ToList();
    }
}
