namespace Orchestra.Contracts.Notifier;

public class PushMessage : IMessage
{
    public PushMessage(string subject, string content, IMessageOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(subject);
        ArgumentNullException.ThrowIfNull(content);
        Subject = subject;
        Content = content;
        Options = options;
    }

    public string Subject { get; private set; }
    public string Content { get; private set; }
    public string? Transport { get; private set; }
    public IMessageOptions? Options { get; private set; }
    public string? RecipientId => Options?.RecipientId;

    public PushMessage WithTransport(string? transport)
    {
        Transport = transport;
        return this;
    }

    public PushMessage WithOptions(IMessageOptions? options)
    {
        Options = options;
        return this;
    }

    public static PushMessage FromNotification(Notification notification, IRecipient? recipient = null)
    {
        ArgumentNullException.ThrowIfNull(notification);
        return new PushMessage(notification.Subject, notification.Content);
    }
}