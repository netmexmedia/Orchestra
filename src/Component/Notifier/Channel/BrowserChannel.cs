using Orchestra.Contracts.Notifier;
using Orchestra.Contracts.Service;

namespace Orchestra.Component.Notifier.Channel;

public sealed record BrowserNotificationRecord(
    string Subject,
    string Content,
    string Importance,
    string? Emoji,
    IRecipient Recipient,
    DateTimeOffset CreatedAt);

public class BrowserChannel : INotificationChannel, IResettable
{
    private readonly Lock _lock = new();
    private readonly List<BrowserNotificationRecord> _notifications = [];

    public string Name => NotifierConstants.BrowserChannelName;

    public IReadOnlyList<BrowserNotificationRecord> Notifications
    {
        get
        {
            lock (_lock)
            {
                return [.. _notifications];
            }
        }
    }

    public Task SendAsync(Notification notification, IRecipient recipient, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(notification);
        ArgumentNullException.ThrowIfNull(recipient);

        lock (_lock)
        {
            _notifications.Add(new BrowserNotificationRecord(
                notification.Subject,
                notification.Content,
                notification.Importance,
                notification.Emoji,
                recipient,
                DateTimeOffset.UtcNow));
        }

        return Task.CompletedTask;
    }

    public IReadOnlyList<BrowserNotificationRecord> Flush()
    {
        lock (_lock)
        {
            var copy = _notifications.ToArray();
            _notifications.Clear();
            return copy;
        }
    }

    public void Reset()
    {
        lock (_lock)
        {
            _notifications.Clear();
        }
    }
}