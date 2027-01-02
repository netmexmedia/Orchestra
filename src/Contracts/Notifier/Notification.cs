namespace Orchestra.Contracts.Notifier;

public class Notification
{
    private readonly List<string> _channels = [];

    public Notification(string subject, params string[] channels)
    {
        ArgumentNullException.ThrowIfNull(subject);
        Subject = subject;
        if (channels is { Length: > 0 })
        {
            WithChannels(channels);
        }
    }

    public string Subject { get; private set; }
    public string Content { get; private set; } = string.Empty;
    public string Importance { get; private set; } = NotificationImportance.Medium;
    public string? Emoji { get; private set; }
    public System.Exception? Exception { get; private set; }
    public IReadOnlyList<string> Channels => _channels;

    public Notification WithSubject(string subject)
    {
        ArgumentNullException.ThrowIfNull(subject);
        Subject = subject;
        return this;
    }

    public Notification WithContent(string content)
    {
        ArgumentNullException.ThrowIfNull(content);
        Content = content;
        return this;
    }

    public Notification WithImportance(string importance)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(importance);
        Importance = importance.ToLowerInvariant();
        return this;
    }

    public Notification WithEmoji(string? emoji)
    {
        Emoji = emoji;
        return this;
    }

    public Notification WithException(System.Exception? exception)
    {
        Exception = exception;
        if (exception is not null && string.IsNullOrEmpty(Content))
        {
            Content = exception.Message;
        }
        return this;
    }

    public Notification WithChannels(params string[] channels)
    {
        ArgumentNullException.ThrowIfNull(channels);
        _channels.Clear();
        foreach (var channel in channels)
        {
            if (string.IsNullOrWhiteSpace(channel))
                throw new ArgumentException("Channel name cannot be null or whitespace.", nameof(channels));

            if (!_channels.Contains(channel, StringComparer.OrdinalIgnoreCase))
            {
                _channels.Add(channel);
            }
        }
        return this;
    }
}
