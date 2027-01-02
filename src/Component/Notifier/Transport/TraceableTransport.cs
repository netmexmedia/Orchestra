using Orchestra.Contracts.Notifier;
using Orchestra.Contracts.Service;

namespace Orchestra.Component.Notifier.Transport;

public sealed class TraceableTransport(ITransport inner) : ITransport, IResettable
{
    private readonly ITransport _inner = inner ?? throw new ArgumentNullException(nameof(inner));
    private readonly Lock _lock = new();
    private readonly List<NotifierTraceEntry> _entries = [];

    public string Name => _inner.Name;

    public IReadOnlyList<NotifierTraceEntry> Entries
    {
        get
        {
            lock (_lock)
            {
                return [.. _entries];
            }
        }
    }

    public bool Supports(IMessage message) => _inner.Supports(message);

    public async Task<SentMessage?> SendAsync(IMessage message, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);

        try
        {
            var sent = await _inner.SendAsync(message, cancellationToken);
            lock (_lock)
            {
                _entries.Add(new NotifierTraceEntry(message, _inner.Name, DateTimeOffset.UtcNow, sent));
            }
            return sent;
        }
        catch (System.Exception ex)
        {
            lock (_lock)
            {
                _entries.Add(new NotifierTraceEntry(message, _inner.Name, DateTimeOffset.UtcNow, Error: ex));
            }
            throw;
        }
    }

    public void Reset()
    {
        lock (_lock)
        {
            _entries.Clear();
        }

        if (_inner is IResettable resettable)
        {
            resettable.Reset();
        }
    }
}