using Orchestra.Contracts.Notifier;

namespace Orchestra.Component.Notifier.Channel;

public class PushChannel(ITexter texter, string? transportName = null) : INotificationChannel
{
    private readonly ITexter _texter = texter ?? throw new ArgumentNullException(nameof(texter));

    public string Name => NotifierConstants.PushChannelName;

    public bool Supports(Notification notification, IRecipient recipient) => true;

    public Task SendAsync(Notification notification, IRecipient recipient, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(notification);
        ArgumentNullException.ThrowIfNull(recipient);

        var message = PushMessage.FromNotification(notification, recipient);
        if (!string.IsNullOrWhiteSpace(transportName))
            message.WithTransport(transportName);

        return _texter.SendAsync(message, cancellationToken);
    }
}