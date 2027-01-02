using Orchestra.Contracts.Notifier;

namespace Orchestra.Component.Notifier.Channel;

public class NullChannel(string name = NotifierConstants.NullChannelName) : INotificationChannel
{
    public string Name { get; } = string.IsNullOrWhiteSpace(name)
        ? throw new ArgumentException("Channel name cannot be null or whitespace.", nameof(name))
        : name;

    public Task SendAsync(Notification notification, IRecipient recipient, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(notification);
        ArgumentNullException.ThrowIfNull(recipient);
        return Task.CompletedTask;
    }
}