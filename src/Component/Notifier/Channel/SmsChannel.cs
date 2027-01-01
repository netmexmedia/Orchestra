using Orchestra.Component.Notifier.Exception;
using Orchestra.Contracts.Notifier;

namespace Orchestra.Component.Notifier.Channel;

public class SmsChannel(ITexter texter, string? from = null, string? transportName = null) : INotificationChannel
{
    private readonly ITexter _texter = texter ?? throw new ArgumentNullException(nameof(texter));

    public string Name => NotifierConstants.SmsChannelName;

    public bool Supports(Notification notification, IRecipient recipient) =>
        recipient is ISmsRecipient smsRecipient && !string.IsNullOrWhiteSpace(smsRecipient.Phone);

    public Task SendAsync(Notification notification, IRecipient recipient, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(notification);
        ArgumentNullException.ThrowIfNull(recipient);

        if (recipient is not ISmsRecipient smsRecipient || string.IsNullOrWhiteSpace(smsRecipient.Phone))
            throw new NotifierTransportException("Cannot send SMS notification: recipient phone number is empty.");

        var message = SmsMessage.FromNotification(notification, smsRecipient);
        if (!string.IsNullOrWhiteSpace(from))
            message.WithFrom(from);
        if (!string.IsNullOrWhiteSpace(transportName))
            message.WithTransport(transportName);

        return _texter.SendAsync(message, cancellationToken);
    }
}