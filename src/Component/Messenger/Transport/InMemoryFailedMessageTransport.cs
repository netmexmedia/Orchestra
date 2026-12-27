using System.Collections.Concurrent;
using Orchestra.Contracts.Messenger;
using Orchestra.Contracts.Messenger.Stamp;

namespace Orchestra.Component.Messenger.Transport;

public sealed class InMemoryFailedMessageTransport : IFailedMessageTransport
{
    private readonly ConcurrentDictionary<string, FailedMessageEntry> _entries = new(StringComparer.OrdinalIgnoreCase);

    public Task<string> SendAsync(Envelope envelope, System.Exception exception, CancellationToken cancellationToken = default)
    {
        var id = envelope.Last<TransportMessageIdStamp>()?.Id ?? Guid.NewGuid().ToString("N")[..12];
        var stampedEnvelope = envelope.Has<TransportMessageIdStamp>()
            ? envelope
            : envelope.With(new TransportMessageIdStamp(id));

        var entry = new FailedMessageEntry(
            id,
            stampedEnvelope,
            $"{exception.GetType().Name}: {exception.Message}",
            DateTimeOffset.UtcNow);

        _entries[id] = entry;
        return Task.FromResult(id);
    }

    public Task<IReadOnlyList<FailedMessageEntry>> AllAsync(CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<FailedMessageEntry>>(
            _entries.Values.OrderByDescending(e => e.FailedAt).ToList());

    public Task<FailedMessageEntry?> FindAsync(string id, CancellationToken cancellationToken = default)
        => Task.FromResult(_entries.GetValueOrDefault(id));

    public Task<bool> RemoveAsync(string id, CancellationToken cancellationToken = default)
        => Task.FromResult(_entries.TryRemove(id, out _));

    public Task ClearAsync(CancellationToken cancellationToken = default)
    {
        _entries.Clear();
        return Task.CompletedTask;
    }
}