using Orchestra.Contracts.Mailer;

namespace Orchestra.Component.Mailer.Transport;

public sealed class SmtpTransportFactory(TimeProvider? timeProvider = null) : AbstractTransportFactory
{
    protected override IReadOnlyCollection<string> SupportedSchemes { get; } =
    [
        MailerConstants.SmtpScheme,
        MailerConstants.SmtpsScheme
    ];

    public override ITransport Create(Dsn dsn)
    {
        ArgumentNullException.ThrowIfNull(dsn);

        var isSmtps = dsn.Scheme.Equals(MailerConstants.SmtpsScheme, StringComparison.OrdinalIgnoreCase);
        var port = dsn.Port ?? (isSmtps ? MailerConstants.ImplicitTlsSmtpPort : MailerConstants.PlainSmtpPort);
        var defaultTls = isSmtps || port is MailerConstants.DefaultSmtpPort or MailerConstants.ImplicitTlsSmtpPort;
        var tls = dsn.Options.ContainsKey("tls")
            ? dsn.GetBoolOption("tls", defaultTls)
            : dsn.GetBoolOption("auto_tls", defaultTls);

        var transport = new SmtpTransport(
            dsn.Host,
            port,
            tls,
            dsn.User,
            dsn.Password,
            timeProvider);

        var timeoutSeconds = dsn.GetIntOption("timeout");
        if (timeoutSeconds is > 0)
        {
            transport.Timeout = TimeSpan.FromSeconds(timeoutSeconds.Value);
        }

        return transport;
    }
}