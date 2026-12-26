using Orchestra.Component.Notifier.Exception;
using Orchestra.Contracts.Notifier;

namespace Orchestra.Component.Notifier;

public class ChannelNotifier(IEnumerable<INotificationChannel> channels) : INotifier
{
    private readonly Dictionary<string, INotificationChannel> _channels = channels
        .ToDictionary(c => c.Name, StringComparer.OrdinalIgnoreCase);

    public IReadOnlyCollection<string> RegisteredChannels => _channels.Keys;

    public async Task SendAsync(Notification notification, Recipient recipient, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(notification);
        ArgumentNullException.ThrowIfNull(recipient);

        foreach (var channelName in notification.Channels)
        {
            if (!_channels.TryGetValue(channelName, out var channel))
                throw new ChannelNotFoundException(channelName);

            await channel.SendAsync(notification, recipient, cancellationToken);
        }
    }
}