namespace Orchestra.Contracts.Notifier;

public interface INotifier
{
    Task SendAsync(Notification notification, Recipient recipient, CancellationToken cancellationToken = default);
}