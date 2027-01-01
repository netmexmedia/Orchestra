using Orchestra.Contracts.Notifier;

namespace Orchestra.Component.Notifier.Channel;

public class ChatChannel(IChatter chatter, string? transportName = null) : INotificationChannel
{
    private readonly IChatter _chatter = chatter ?? throw new ArgumentNullException(nameof(chatter));

    public string Name => NotifierConstants.ChatChannelName;

    public bool Supports(Notification notification, IRecipient recipient) => true;

    public Task SendAsync(Notification notification, IRecipient recipient, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(notification);
        ArgumentNullException.ThrowIfNull(recipient);

        var message = ChatMessage.FromNotification(notification, recipient);
        if (!string.IsNullOrWhiteSpace(transportName))
        {
            message.WithTransport(transportName);
        }

        return _chatter.SendAsync(message, cancellationToken);
    }
}