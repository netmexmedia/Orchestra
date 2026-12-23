namespace Orchestra.Contracts.Notifier;

public interface INotificationChannel
{
    string Name { get; }
    Task SendAsync(Notification notification, Recipient recipient, CancellationToken cancellationToken = default);
}