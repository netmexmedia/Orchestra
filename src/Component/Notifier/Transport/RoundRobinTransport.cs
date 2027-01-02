using Orchestra.Component.Notifier.Exception;
using Orchestra.Contracts.Notifier;
using Orchestra.Contracts.Service;

namespace Orchestra.Component.Notifier.Transport;

public sealed class RoundRobinTransport : ITransport, IResettable
{
    private readonly Lock _lock = new();
    private readonly List<ITransport> _transports;
    private readonly Dictionary<ITransport, DateTimeOffset> _deadTransports = [];
    private readonly TimeSpan _retryPeriod;
    private int _cursor;

    public RoundRobinTransport(IEnumerable<ITransport> transports, TimeSpan? retryPeriod = null)
    {
        ArgumentNullException.ThrowIfNull(transports);
        _transports = transports.ToList();
        if (_transports.Count == 0)
            throw new InvalidArgumentException("RoundRobinTransport requires at least one transport.");

        _retryPeriod = retryPeriod ?? TimeSpan.FromSeconds(60);
    }

    public string Name => $"roundrobin({string.Join(" && ", _transports.Select(t => t.Name))})";

    public bool Supports(IMessage message) => _transports.Any(t => t.Supports(message));

    public async Task<SentMessage?> SendAsync(IMessage message, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);

        List<System.Exception> exceptions = [];
        var candidates = GetNextCandidates();

        foreach (var transport in candidates)
        {
            if (!transport.Supports(message))
                continue;

            try
            {
                var sent = await transport.SendAsync(message, cancellationToken);
                MarkAlive(transport);
                return sent;
            }
            catch (System.Exception ex)
            {
                MarkDead(transport);
                exceptions.Add(ex);
            }
        }

        if (exceptions.Count == 0)
            throw new UnsupportedMessageTypeException(message);

        throw new TransportException(
            $"All transports in round-robin failed to send message \"{message.Subject}\".",
            message,
            innerException: exceptions.Count == 1 ? exceptions[0] : new AggregateException(exceptions));
    }

    private List<ITransport> GetNextCandidates()
    {
        lock (_lock)
        {
            var now = DateTimeOffset.UtcNow;
            var start = _cursor;
            _cursor = (_cursor + 1) % _transports.Count;

            var result = new List<ITransport>(_transports.Count);
            for (var i = 0; i < _transports.Count; i++)
            {
                var candidate = _transports[(start + i) % _transports.Count];
                if (_deadTransports.TryGetValue(candidate, out var deadUntil) && deadUntil > now)
                    continue;

                _deadTransports.Remove(candidate);
                result.Add(candidate);
            }

            if (result.Count == 0)
            {
                _deadTransports.Clear();
                for (var i = 0; i < _transports.Count; i++)
                {
                    result.Add(_transports[(start + i) % _transports.Count]);
                }
            }

            return result;
        }
    }

    private void MarkDead(ITransport transport)
    {
        lock (_lock)
        {
            _deadTransports[transport] = DateTimeOffset.UtcNow.Add(_retryPeriod);
        }
    }

    private void MarkAlive(ITransport transport)
    {
        lock (_lock)
        {
            _deadTransports.Remove(transport);
        }
    }

    public void Reset()
    {
        lock (_lock)
        {
            _deadTransports.Clear();
            _cursor = 0;
        }

        foreach (var transport in _transports.OfType<IResettable>())
        {
            transport.Reset();
        }
    }
}
