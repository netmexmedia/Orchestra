namespace Orchestra.Component.Mailer.Exception;

public class UnsupportedSchemeException(string dsn)
    : InvalidOperationException($"Unsupported MAILER_DSN scheme: \"{dsn}\"."), IMailerException
{
    public string Dsn { get; } = dsn;
}