namespace Orchestra.Component.Mailer.Exception;

public class UnsupportedSchemeException(string dsn, IEnumerable<string>? supportedSchemes = null)
    : MailerException(BuildMessage(dsn, supportedSchemes))
{
    public string Dsn { get; } = dsn;

    private static string BuildMessage(string dsn, IEnumerable<string>? supportedSchemes)
    {
        var schemes = supportedSchemes?.ToList();
        return schemes is { Count: > 0 }
            ? $"Unsupported MAILER_DSN scheme: \"{dsn}\". Supported schemes are: {string.Join(", ", schemes)}."
            : $"Unsupported MAILER_DSN scheme: \"{dsn}\".";
    }
}