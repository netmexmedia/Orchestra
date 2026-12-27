using Orchestra.Component.Notifier.Exception;
using Orchestra.Contracts.Mailer;
using Orchestra.Contracts.Notifier;

namespace Orchestra.Component.Notifier.Channel;

public class EmailChannel(IMailer mailer, string fromAddress = NotifierConstants.DefaultFromAddress) : INotificationChannel
{
    public string Name => NotifierConstants.EmailChannelName;

    public Task SendAsync(Notification notification, Recipient recipient, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(recipient.Email))
            throw new NotifierTransportException("Cannot send email notification: recipient email address is empty.");

        var email = new Email()
            .From(fromAddress)
            .To(recipient.Email)
            .Subject($"[{notification.Importance.ToUpperInvariant()}] {notification.Subject}")
            .Text(notification.Content);

        return mailer.SendAsync(email, cancellationToken);
    }
}