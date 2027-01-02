using Orchestra.Component.Messenger.Exception;
using Orchestra.Contracts.Messenger;
using Orchestra.Contracts.Messenger.Stamp;

namespace Orchestra.Component.Messenger;

public sealed class RoutableMessageBus : IMessageBus
{
    private readonly Lock _lock = new();
    private readonly Dictionary<string, IMessageBus> _buses = new(StringComparer.Ordinal);
    private readonly IMessageBus? _fallbackBus;

    public RoutableMessageBus(
        IReadOnlyDictionary<string, IMessageBus>? buses = null,
        IMessageBus? fallbackBus = null)
    {
        _fallbackBus = fallbackBus;
        if (buses is not null)
        {
            foreach (var (name, bus) in buses)
                AddBus(name, bus);
        }
    }

    public void AddBus(string name, IMessageBus bus)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(bus);

        lock (_lock)
            _buses[name] = bus;
    }

    public IMessageBus GetMessageBus(string busName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(busName);

        lock (_lock)
        {
            if (_buses.TryGetValue(busName, out var bus))
                return bus;
        }

        throw new MessengerException($"Bus \"{busName}\" is not registered.");
    }

    public Task DispatchAsync<TMessage>(TMessage message, CancellationToken cancellationToken = default)
        where TMessage : class
        => DispatchEnvelopeAsync(message, stamps: null, cancellationToken);

    public Task<Envelope> DispatchEnvelopeAsync(
        object message,
        IEnumerable<IStamp>? stamps = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);

        var envelope = new Envelope(message, stamps);
        var busStamp = envelope.Last<BusNameStamp>();

        IMessageBus targetBus;
        if (busStamp is not null)
        {
            targetBus = GetMessageBus(busStamp.BusName);
        }
        else if (_fallbackBus is not null)
        {
            targetBus = _fallbackBus;
        }
        else
        {
            throw new MessengerException("Envelope does not have a BusNameStamp and no fallback bus is configured.");
        }

        return targetBus.DispatchEnvelopeAsync(envelope, cancellationToken: cancellationToken);
    }
}
