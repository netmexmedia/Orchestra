using System.Runtime.CompilerServices;
using System.Threading.Channels;
using Orchestra.Component.Messenger.Serializer;
using Orchestra.Contracts.Messenger;
using Orchestra.Contracts.Messenger.Stamp;

namespace Orchestra.Component.Messenger.Transport;

public sealed class InMemoryTransport : ITransport
{
    private readonly Lock _lock = new();
    private readonly Channel<Envelope> _channel = Channel.CreateUnbounded<Envelope>();
    private readonly List<Envelope> _sent = [];
    private readonly List<Envelope> _acknowledged = [];
    private readonly List<Envelope> _rejected = [];
    private readonly IMessageSerializer? _serializer;
    private long _nextId;

    public string Name { get; }

    public IReadOnlyList<Envelope> Sent
    {
        get { lock (_lock) return [.. _sent]; }
    }

    public IReadOnlyList<Envelope> Acknowledged
    {
        get { lock (_lock) return [.. _acknowledged]; }
    }

    public IReadOnlyList<Envelope> Rejected
    {
        get { lock (_lock) return [.. _rejected]; }
    }

    public int QueueCount => _channel.Reader.Count;

    public InMemoryTransport(string name = "in-memory", IMessageSerializer? serializer = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        Name = name;
        _serializer = serializer;
    }

    public async Task<Envelope> SendAsync(Envelope envelope, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(envelope);

        var stamped = envelope.Has<TransportMessageIdStamp>()
            ? envelope
            : envelope.With(new TransportMessageIdStamp(Interlocked.Increment(ref _nextId).ToString()));

        if (_serializer is not null)
        {
            var encoded = _serializer.Encode(stamped);
            stamped = _serializer.Decode(encoded);
        }

        lock (_lock)
            _sent.Add(stamped);

        await _channel.Writer.WriteAsync(stamped, cancellationToken);
        return stamped;
    }

    public async IAsyncEnumerable<Envelope> GetAsync([EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        while (_channel.Reader.TryRead(out var envelope))
        {
            cancellationToken.ThrowIfCancellationRequested();
            yield return envelope.With(new ReceivedStamp(Name));
        }

        await Task.CompletedTask;
    }

    public Task AckAsync(Envelope envelope, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(envelope);

        lock (_lock)
            _acknowledged.Add(envelope);

        return Task.CompletedTask;
    }

    public Task RejectAsync(Envelope envelope, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(envelope);

        lock (_lock)
            _rejected.Add(envelope);

        return Task.CompletedTask;
    }

    public void Reset()
    {
        lock (_lock)
        {
            _sent.Clear();
            _acknowledged.Clear();
            _rejected.Clear();
        }

        while (_channel.Reader.TryRead(out _))
        {
        }
    }
}
