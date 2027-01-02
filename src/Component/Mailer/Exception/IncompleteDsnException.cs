namespace Orchestra.Component.Mailer.Exception;

public class IncompleteDsnException(string message, string? dsn = null)
    : MailerException(message)
{
    public string? Dsn { get; } = dsn;
}