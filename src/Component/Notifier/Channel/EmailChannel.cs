using Orchestra.Contracts.Mailer;
using Orchestra.Contracts.Notifier;

namespace Orchestra.Component.Notifier.Channel;

public class EmailChannel(IMailer mailer, string fromAddress = "noreply@orchestra.dev") : INotificationChannel
{
    public string Name => "email";

    public Task SendAsync(Notification notification, Recipient recipient, CancellationToken cancellationToken = default)
    {
        var email = new Email()
            .From(fromAddress)
            .To(recipient.Email)
            .Subject($"[{notification.Importance.ToUpperInvariant()}] {notification.Subject}")
            .Text(notification.Content);

        return mailer.SendAsync(email, cancellationToken);
    }
}