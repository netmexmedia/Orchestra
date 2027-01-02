namespace Orchestra.Contracts.Notifier;

public class SmsMessage : IMessage
{
    public SmsMessage(string phone, string subject, string? from = null, IMessageOptions? options = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(phone);
        ArgumentNullException.ThrowIfNull(subject);
        Phone = phone;
        Subject = subject;
        From = from;
        Options = options;
    }

    public string Phone { get; private set; }
    public string Subject { get; private set; }
    public string? From { get; private set; }
    public string? Transport { get; private set; }
    public IMessageOptions? Options { get; private set; }
    public string? RecipientId => Phone;

    public SmsMessage WithFrom(string? from)
    {
        From = from;
        return this;
    }

    public SmsMessage WithTransport(string? transport)
    {
        Transport = transport;
        return this;
    }

    public SmsMessage WithOptions(IMessageOptions? options)
    {
        Options = options;
        return this;
    }

    public static SmsMessage FromNotification(Notification notification, ISmsRecipient recipient)
    {
        ArgumentNullException.ThrowIfNull(notification);
        ArgumentNullException.ThrowIfNull(recipient);

        var text = string.IsNullOrWhiteSpace(notification.Content)
            ? notification.Subject
            : $"{notification.Subject}: {notification.Content}";

        return new SmsMessage(recipient.Phone, text);
    }
}