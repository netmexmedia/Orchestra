namespace Orchestra.Contracts.Notifier;

public interface ITransport
{
    string Name { get; }
    bool Supports(IMessage message);
    Task<SentMessage?> SendAsync(IMessage message, CancellationToken cancellationToken = default);
}