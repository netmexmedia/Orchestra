using Orchestra.Component.Mailer.Exception;
using Orchestra.Contracts.Mailer;

namespace Orchestra.Component.Mailer.Transport;

public abstract class AbstractTransportFactory : ITransportFactory
{
    protected abstract IReadOnlyCollection<string> SupportedSchemes { get; }

    public ITransport Create(string dsn)
    {
        var parsed = Dsn.FromString(dsn);
        if (!Supports(parsed))
        {
            throw new UnsupportedSchemeException(dsn, SupportedSchemes);
        }

        return Create(parsed);
    }

    public bool Supports(string dsn)
    {
        if (string.IsNullOrWhiteSpace(dsn))
        {
            return false;
        }

        try
        {
            return Supports(Dsn.FromString(dsn));
        }
        catch (MailerException)
        {
            return false;
        }
    }

    public bool Supports(Dsn dsn)
    {
        ArgumentNullException.ThrowIfNull(dsn);
        return SupportedSchemes.Contains(dsn.Scheme, StringComparer.OrdinalIgnoreCase);
    }

    public abstract ITransport Create(Dsn dsn);

    protected static string GetRequiredUser(Dsn dsn)
    {
        if (string.IsNullOrEmpty(dsn.User))
        {
            throw new IncompleteDsnException($"User is not set for scheme \"{dsn.Scheme}\".");
        }

        return dsn.User;
    }

    protected static string GetRequiredPassword(Dsn dsn)
    {
        if (string.IsNullOrEmpty(dsn.Password))
        {
            throw new IncompleteDsnException($"Password is not set for scheme \"{dsn.Scheme}\".");
        }

        return dsn.Password;
    }
}