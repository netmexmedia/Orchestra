using System.Collections.Concurrent;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Threading.Channels;
using Orchestra.Component.Broadcast.Exception;
using Orchestra.Component.Broadcast.Jwt;
using Orchestra.Contracts.Broadcast;
using Orchestra.Contracts.Service;

namespace Orchestra.Component.Broadcast.Hub;

public sealed class InMemoryHub : IHub, IResettable
{
    private sealed record Subscriber(
        IReadOnlyList<string> Topics,
        IReadOnlyList<string>? AuthorizedTopics,
        Channel<Update> Channel);

    private readonly ConcurrentDictionary<Guid, Subscriber> _subscribers = new();
    private readonly Lock _historyLock = new();
    private readonly LinkedList<Update> _history = new();
    private readonly int _historyCapacity;
    private readonly int _subscriberChannelCapacity;
    private long _sequence;

    public InMemoryHub(
        string url = BroadcastConstants.EndpointPath,
        string? publicUrl = null,
        int historyCapacity = BroadcastConstants.DefaultHistoryCapacity,
        int subscriberChannelCapacity = BroadcastConstants.DefaultSubscriberChannelCapacity)
    {
        if (string.IsNullOrWhiteSpace(url))
            throw new InvalidArgumentException("Hub URL cannot be null or whitespace.");

        if (historyCapacity < 0)
            throw new InvalidArgumentException("History capacity cannot be negative.");

        if (subscriberChannelCapacity <= 0)
            throw new InvalidArgumentException("Subscriber channel capacity must be greater than zero.");

        Url = url;
        PublicUrl = string.IsNullOrWhiteSpace(publicUrl) ? url : publicUrl;
        _historyCapacity = historyCapacity;
        _subscriberChannelCapacity = subscriberChannelCapacity;
    }

    public string Url { get; }

    public string PublicUrl { get; }

    public int SubscriberCount => _subscribers.Count;

    public int HistoryCount
    {
        get
        {
            lock (_historyLock)
                return _history.Count;
        }
    }

    public Task<string> PublishAsync(Update update, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(update);
        cancellationToken.ThrowIfCancellationRequested();

        var seq = Interlocked.Increment(ref _sequence);
        var eventId = update.Id ?? $"urn:orchestra:event:{seq.ToString(CultureInfo.InvariantCulture)}";
        var stamped = update with { Id = eventId };

        if (_historyCapacity > 0)
        {
            lock (_historyLock)
            {
                _history.AddLast(stamped);
                while (_history.Count > _historyCapacity)
                    _history.RemoveFirst();
            }
        }

        foreach (var (_, sub) in _subscribers)
        {
            if (CanDeliver(sub.Topics, sub.AuthorizedTopics, stamped))
                sub.Channel.Writer.TryWrite(stamped);
        }

        return Task.FromResult(eventId);
    }

    public async IAsyncEnumerable<Update> SubscribeAsync(
        IReadOnlyList<string> topics,
        string? lastEventId = null,
        IReadOnlyList<string>? authorizedTopics = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(topics);

        if (topics.Count == 0)
            throw new InvalidArgumentException("At least one topic must be specified when subscribing.");

        for (var i = 0; i < topics.Count; i++)
        {
            if (string.IsNullOrWhiteSpace(topics[i]))
                throw new InvalidArgumentException($"Subscribed topic at index {i} cannot be null or whitespace.");
        }

        var id = Guid.NewGuid();
        var channel = Channel.CreateBounded<Update>(new BoundedChannelOptions(_subscriberChannelCapacity)
        {
            FullMode = BoundedChannelFullMode.DropOldest,
            SingleReader = true,
            SingleWriter = false
        });

        List<Update>? replayUpdates = null;
        lock (_historyLock)
        {
            _subscribers[id] = new Subscriber(topics, authorizedTopics, channel);

            if (!string.IsNullOrWhiteSpace(lastEventId) && _history.Count > 0)
            {
                replayUpdates = CollectReplayUpdatesLocked(topics, authorizedTopics, lastEventId);
            }
        }

        try
        {
            if (replayUpdates is not null)
            {
                var replayedIds = new HashSet<string>(StringComparer.Ordinal);
                foreach (var update in replayUpdates)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    if (update.Id is not null)
                        replayedIds.Add(update.Id);
                    yield return update;
                }

                await foreach (var update in channel.Reader.ReadAllAsync(cancellationToken))
                {
                    if (update.Id is not null && replayedIds.Remove(update.Id))
                        continue;

                    yield return update;
                }
            }
            else
            {
                await foreach (var update in channel.Reader.ReadAllAsync(cancellationToken))
                {
                    yield return update;
                }
            }
        }
        finally
        {
            _subscribers.TryRemove(id, out _);
            channel.Writer.TryComplete();
        }
    }

    public IAsyncEnumerable<Update> SubscribeAsync(
        IReadOnlyList<string> topics,
        CancellationToken cancellationToken)
    {
        return SubscribeAsync(topics, lastEventId: null, authorizedTopics: null, cancellationToken);
    }

    public void Reset()
    {
        foreach (var (id, sub) in _subscribers)
        {
            if (_subscribers.TryRemove(id, out _))
                sub.Channel.Writer.TryComplete();
        }

        lock (_historyLock)
            _history.Clear();

        Interlocked.Exchange(ref _sequence, 0);
    }

    private List<Update> CollectReplayUpdatesLocked(
        IReadOnlyList<string> subscribedTopics,
        IReadOnlyList<string>? authorizedTopics,
        string lastEventId)
    {
        var result = new List<Update>();
        var foundCursor = false;

        foreach (var entry in _history)
        {
            if (!foundCursor)
            {
                if (string.Equals(entry.Id, lastEventId, StringComparison.Ordinal))
                    foundCursor = true;
                continue;
            }

            if (CanDeliver(subscribedTopics, authorizedTopics, entry))
                result.Add(entry);
        }

        return result;
    }

    private static bool CanDeliver(
        IReadOnlyList<string> subscribedTopics,
        IReadOnlyList<string>? authorizedTopics,
        Update update)
    {
        if (!MatchesAnyTopic(subscribedTopics, update.Topics))
            return false;

        if (!update.Private)
            return true;

        if (authorizedTopics is null || authorizedTopics.Count == 0)
            return false;

        foreach (var topic in update.Topics)
        {
            if (BroadcastTokenValidator.IsTopicAuthorized(authorizedTopics, topic))
                return true;
        }

        return false;
    }

    private static bool MatchesAnyTopic(IReadOnlyList<string> subscribed, IReadOnlyList<string> published)
    {
        foreach (var sub in subscribed)
        {
            if (sub == BroadcastConstants.WildcardTopic)
                return true;

            foreach (var pub in published)
            {
                if (BroadcastTokenValidator.MatchesTopicPattern(sub, pub))
                    return true;
            }
        }

        return false;
    }
}
