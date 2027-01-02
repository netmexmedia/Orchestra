namespace Orchestra.Contracts.Mailer;

public interface IMailer
{
    Task SendAsync(Email email, Envelope? envelope = null, CancellationToken cancellationToken = default);

    Task SendAsync(Email email, CancellationToken cancellationToken) =>
        SendAsync(email, null, cancellationToken);
}