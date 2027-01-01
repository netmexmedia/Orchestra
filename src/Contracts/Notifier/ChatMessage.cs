namespace Orchestra.Contracts.Notifier;

public class ChatMessage : IMessage
{
    public ChatMessage(string subject, IMessageOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(subject);
        Subject = subject;
        Options = options;
    }

    public string Subject { get; private set; }
    public string? Transport { get; private set; }
    public IMessageOptions? Options { get; private set; }
    public string? RecipientId => Options?.RecipientId;

    public ChatMessage WithSubject(string subject)
    {
        ArgumentNullException.ThrowIfNull(subject);
        Subject = subject;
        return this;
    }

    public ChatMessage WithTransport(string? transport)
    {
        Transport = transport;
        return this;
    }

    public ChatMessage WithOptions(IMessageOptions? options)
    {
        Options = options;
        return this;
    }

    public static ChatMessage FromNotification(Notification notification, IRecipient? recipient = null)
    {
        ArgumentNullException.ThrowIfNull(notification);
        var prefix = string.IsNullOrWhiteSpace(notification.Emoji)
            ? $"[{notification.Importance.ToUpperInvariant()}]"
            : notification.Emoji;
        var text = string.IsNullOrWhiteSpace(notification.Content)
            ? $"{prefix} {notification.Subject}"
            : $"{prefix} {notification.Subject}\n{notification.Content}";

        return new ChatMessage(text);
    }
}