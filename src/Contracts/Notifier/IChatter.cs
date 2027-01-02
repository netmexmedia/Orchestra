namespace Orchestra.Contracts.Notifier;

public interface IChatter
{
    Task<SentMessage?> SendAsync(ChatMessage message, CancellationToken cancellationToken = default);
}