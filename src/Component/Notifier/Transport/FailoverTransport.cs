using Orchestra.Component.Notifier.Exception;
using Orchestra.Contracts.Notifier;
using Orchestra.Contracts.Service;

namespace Orchestra.Component.Notifier.Transport;

public sealed class FailoverTransport : ITransport, IResettable
{
    private readonly Lock _lock = new();
    private readonly List<ITransport> _transports;
    private readonly Dictionary<ITransport, DateTimeOffset> _deadTransports = [];
    private readonly TimeSpan _retryPeriod;
    private int _currentIndex;

    public FailoverTransport(IEnumerable<ITransport> transports, TimeSpan? retryPeriod = null)
    {
        ArgumentNullException.ThrowIfNull(transports);
        _transports = transports.ToList();
        if (_transports.Count == 0)
            throw new InvalidArgumentException("FailoverTransport requires at least one transport.");

        _retryPeriod = retryPeriod ?? TimeSpan.FromSeconds(60);
    }

    public string Name => $"failover({string.Join(" || ", _transports.Select(t => t.Name))})";

    public bool Supports(IMessage message) => _transports.Any(t => t.Supports(message));

    public async Task<SentMessage?> SendAsync(IMessage message, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);

        List<System.Exception> exceptions = [];
        var candidates = GetOrderedCandidates();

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
            $"All transports in failover failed to send message \"{message.Subject}\".",
            message,
            innerException: exceptions.Count == 1 ? exceptions[0] : new AggregateException(exceptions));
    }

    private List<ITransport> GetOrderedCandidates()
    {
        lock (_lock)
        {
            var now = DateTimeOffset.UtcNow;
            var result = new List<ITransport>(_transports.Count);

            for (var i = 0; i < _transports.Count; i++)
            {
                var idx = (_currentIndex + i) % _transports.Count;
                var candidate = _transports[idx];
                if (_deadTransports.TryGetValue(candidate, out var deadUntil) && deadUntil > now)
                    continue;

                _deadTransports.Remove(candidate);
                result.Add(candidate);
            }

            // If all transports are currently marked dead, retry all in order
            if (result.Count == 0)
            {
                _deadTransports.Clear();
                result.AddRange(_transports);
            }

            return result;
        }
    }

    private void MarkDead(ITransport transport)
    {
        lock (_lock)
        {
            _deadTransports[transport] = DateTimeOffset.UtcNow.Add(_retryPeriod);
            var idx = _transports.IndexOf(transport);
            if (idx >= 0)
            {
                _currentIndex = (idx + 1) % _transports.Count;
            }
        }
    }

    private void MarkAlive(ITransport transport)
    {
        lock (_lock)
        {
            _deadTransports.Remove(transport);
            var idx = _transports.IndexOf(transport);
            if (idx >= 0)
            {
                _currentIndex = idx;
            }
        }
    }

    public void Reset()
    {
        lock (_lock)
        {
            _deadTransports.Clear();
            _currentIndex = 0;
        }

        foreach (var transport in _transports.OfType<IResettable>())
        {
            transport.Reset();
        }
    }
}
