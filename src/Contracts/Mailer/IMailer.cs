namespace Orchestra.Contracts.Mailer;

public interface IMailer
{
    Task SendAsync(Email email, CancellationToken cancellationToken = default);
}