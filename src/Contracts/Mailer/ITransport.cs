namespace Orchestra.Contracts.Mailer;

public interface ITransport
{
    Task<SentMessage?> SendAsync(Email email, Envelope? envelope = null, CancellationToken cancellationToken = default);
}