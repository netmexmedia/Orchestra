using System.Diagnostics;
using Orchestra.Contracts.Broadcast;
using Orchestra.Contracts.Service;

namespace Orchestra.Component.Broadcast.Hub;

public sealed class TraceableHub(IHub innerHub, TimeProvider? timeProvider = null) : IHub, IResettable
{
    private readonly IHub _innerHub = innerHub ?? throw new ArgumentNullException(nameof(innerHub));
    private readonly TimeProvider _timeProvider = timeProvider ?? TimeProvider.System;
    private readonly Lock _lock = new();
    private readonly List<BroadcastTraceEntry> _messages = [];

    public string Url => _innerHub.Url;

    public string PublicUrl => _innerHub.PublicUrl;

    public IHub InnerHub => _innerHub;

    public int Count
    {
        get
        {
            lock (_lock)
                return _messages.Count;
        }
    }

    public IReadOnlyList<BroadcastTraceEntry> GetMessages()
    {
        lock (_lock)
            return [.. _messages];
    }

    public async Task<string> PublishAsync(Update update, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(update);

        var publishedAt = _timeProvider.GetUtcNow();
        var start = Stopwatch.GetTimestamp();
        var returnedId = await _innerHub.PublishAsync(update, cancellationToken).ConfigureAwait(false);
        var duration = Stopwatch.GetElapsedTime(start);

        lock (_lock)
        {
            _messages.Add(new BroadcastTraceEntry(Url, update, returnedId, publishedAt, duration));
        }

        return returnedId;
    }

    public void Reset()
    {
        lock (_lock)
            _messages.Clear();

        if (_innerHub is IResettable resettable)
            resettable.Reset();
    }
}