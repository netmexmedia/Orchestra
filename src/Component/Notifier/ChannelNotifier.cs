using Orchestra.Contracts.Notifier;

namespace Orchestra.Component.Notifier;

public class ChannelNotifier(IEnumerable<INotificationChannel> channels, IChannelPolicy? policy = null)
    : Notifier(channels, policy);