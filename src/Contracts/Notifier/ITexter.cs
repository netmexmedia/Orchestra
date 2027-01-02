namespace Orchestra.Contracts.Notifier;

public interface ITexter
{
    Task<SentMessage?> SendAsync(IMessage message, CancellationToken cancellationToken = default);
}