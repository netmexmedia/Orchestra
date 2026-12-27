using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Threading.Channels;
using Orchestra.Contracts.Broadcast;

namespace Orchestra.Component.Broadcast;

public class InMemoryHub : IHub
{
    private sealed record Subscriber(IReadOnlyList<string> Topics, Channel<Update> Channel);

    private readonly ConcurrentDictionary<Guid, Subscriber> _subscribers = new();

    public int SubscriberCount => _subscribers.Count;

    public Task<string> PublishAsync(Update update, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(update);
        cancellationToken.ThrowIfCancellationRequested();

        var eventId = update.Id ?? Guid.NewGuid().ToString("N");
        var stamped = update with { Id = eventId };

        foreach (var (_, sub) in _subscribers)
        {
            if (MatchesAnyTopic(sub.Topics, stamped.Topics))
            {
                sub.Channel.Writer.TryWrite(stamped);
            }
        }

        return Task.FromResult(eventId);
    }

    public async IAsyncEnumerable<Update> SubscribeAsync(
        IReadOnlyList<string> topics,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(topics);

        var id = Guid.NewGuid();
        var channel = Channel.CreateUnbounded<Update>();
        _subscribers[id] = new Subscriber(topics, channel);

        try
        {
            await foreach (var update in channel.Reader.ReadAllAsync(cancellationToken))
            {
                yield return update;
            }
        }
        finally
        {
            _subscribers.TryRemove(id, out _);
            channel.Writer.TryComplete();
        }
    }

    private static bool MatchesAnyTopic(IReadOnlyList<string> subscribed, IReadOnlyList<string> published)
    {
        if (subscribed.Contains(BroadcastConstants.WildcardTopic))
            return true;

        return subscribed.Any(s => published.Contains(s, StringComparer.OrdinalIgnoreCase));
    }
}
