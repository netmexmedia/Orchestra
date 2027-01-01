using Orchestra.Component.Notifier.Exception;
using Orchestra.Contracts.Notifier;

namespace Orchestra.Component.Notifier.Transport;

public abstract class AbstractTransportFactory : ITransportFactory
{
    protected abstract IReadOnlyList<string> SupportedSchemes { get; }

    public virtual bool Supports(string dsn)
    {
        if (string.IsNullOrWhiteSpace(dsn))
            return false;

        try
        {
            var parsed = Dsn.FromString(dsn);
            return SupportedSchemes.Contains(parsed.Scheme, StringComparer.OrdinalIgnoreCase);
        }
        catch (IncompleteDsnException)
        {
            return false;
        }
    }

    public ITransport Create(string dsn)
    {
        var parsed = Dsn.FromString(dsn);
        if (!SupportedSchemes.Contains(parsed.Scheme, StringComparer.OrdinalIgnoreCase))
            throw new UnsupportedSchemeException(dsn, GetType().Name, SupportedSchemes);

        return CreateFromDsn(parsed);
    }

    protected abstract ITransport CreateFromDsn(Dsn dsn);
}