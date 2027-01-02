using Orchestra.Component.Notifier.Exception;
using Orchestra.Contracts.Mailer;
using Orchestra.Contracts.Notifier;

namespace Orchestra.Component.Notifier.Channel;

public class EmailChannel(IMailer mailer, string fromAddress = NotifierConstants.DefaultFromAddress) : INotificationChannel
{
    private readonly IMailer _mailer = mailer ?? throw new ArgumentNullException(nameof(mailer));
    private readonly string _fromAddress = string.IsNullOrWhiteSpace(fromAddress)
        ? throw new InvalidArgumentException("From address cannot be null or whitespace.")
        : fromAddress;

    public string Name => NotifierConstants.EmailChannelName;

    public bool Supports(Notification notification, IRecipient recipient) =>
        recipient is IEmailRecipient emailRecipient && !string.IsNullOrWhiteSpace(emailRecipient.Email);

    public Task SendAsync(Notification notification, IRecipient recipient, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(notification);
        ArgumentNullException.ThrowIfNull(recipient);

        if (recipient is not IEmailRecipient emailRecipient || string.IsNullOrWhiteSpace(emailRecipient.Email))
            throw new NotifierTransportException("Cannot send email notification: recipient email address is empty.");

        var email = new Email()
            .From(_fromAddress)
            .To(emailRecipient.Email)
            .Subject($"[{notification.Importance.ToUpperInvariant()}] {notification.Subject}")
            .Text(notification.Content);

        return _mailer.SendAsync(email, cancellationToken);
    }
}