namespace Orchestra.Contracts.Notifier;

public interface INotifier
{
    Task SendAsync(Notification notification, Recipient recipient, CancellationToken cancellationToken = default);

    Task SendAsync(Notification notification, IRecipient recipient, CancellationToken cancellationToken = default) =>
        recipient is Recipient concrete
            ? SendAsync(notification, concrete, cancellationToken)
            : throw new NotSupportedException($"Notifier implementation '{GetType().Name}' does not support custom IRecipient '{recipient.GetType().Name}'.");

    async Task SendAsync(Notification notification, IEnumerable<IRecipient> recipients, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(notification);
        ArgumentNullException.ThrowIfNull(recipients);

        foreach (var recipient in recipients)
        {
            await SendAsync(notification, recipient, cancellationToken);
        }
    }
}