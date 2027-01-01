namespace Orchestra.Contracts.Notifier;

public interface INotificationChannel
{
    string Name { get; }

    bool Supports(Notification notification, IRecipient recipient) => true;

    Task SendAsync(Notification notification, IRecipient recipient, CancellationToken cancellationToken = default);
}