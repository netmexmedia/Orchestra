using Orchestra.Component.Notifier.Exception;
using Orchestra.Contracts.Notifier;

namespace Orchestra.Component.Notifier;

public class Notifier : INotifier
{
    private readonly Dictionary<string, INotificationChannel> _channels;
    private readonly IChannelPolicy _policy;

    public Notifier(IEnumerable<INotificationChannel> channels, IChannelPolicy? policy = null)
    {
        ArgumentNullException.ThrowIfNull(channels);

        _channels = new Dictionary<string, INotificationChannel>(StringComparer.OrdinalIgnoreCase);
        foreach (var channel in channels)
        {
            ArgumentNullException.ThrowIfNull(channel);
            if (string.IsNullOrWhiteSpace(channel.Name))
                throw new InvalidArgumentException("Notification channel name cannot be null or whitespace.");

            if (!_channels.TryAdd(channel.Name, channel))
                throw new InvalidArgumentException($"Duplicate notification channel \"{channel.Name}\" registered.");
        }

        _policy = policy ?? new ChannelPolicy();
    }

    public IReadOnlyCollection<string> RegisteredChannels => _channels.Keys;

    public Task SendAsync(Notification notification, Recipient recipient, CancellationToken cancellationToken = default) =>
        SendAsync(notification, (IRecipient)recipient, cancellationToken);

    public async Task SendAsync(Notification notification, IRecipient recipient, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(notification);
        ArgumentNullException.ThrowIfNull(recipient);

        var targetChannelNames = notification.Channels.Count > 0
            ? notification.Channels
            : _policy.GetChannels(notification.Importance);

        if (targetChannelNames.Count == 0)
            throw new LogicException($"No channels configured for notification \"{notification.Subject}\" with importance \"{notification.Importance}\".");

        // Fail-fast: resolve all target channels before dispatching any notification
        var resolvedChannels = new List<INotificationChannel>(targetChannelNames.Count);
        foreach (var channelName in targetChannelNames)
        {
            if (!_channels.TryGetValue(channelName, out var channel))
                throw new ChannelNotFoundException(channelName);

            resolvedChannels.Add(channel);
        }

        foreach (var channel in resolvedChannels)
        {
            if (!channel.Supports(notification, recipient))
                continue;

            await channel.SendAsync(notification, recipient, cancellationToken);
        }
    }
}
