using Orchestra.Contracts.Notifier;

namespace Orchestra.Component.Notifier;

public class ChannelNotifier(IEnumerable<INotificationChannel> channels) : INotifier
{
    private readonly Dictionary<string, INotificationChannel> _channels = channels
        .ToDictionary(c => c.Name, StringComparer.OrdinalIgnoreCase);

    public async Task SendAsync(Notification notification, Recipient recipient, CancellationToken cancellationToken = default)
    {
        foreach (var channelName in notification.Channels)
        {
            if (!_channels.TryGetValue(channelName, out var channel))
                throw new InvalidOperationException($"Notification channel \"{channelName}\" is not registered.");

            await channel.SendAsync(notification, recipient, cancellationToken);
        }
    }
}