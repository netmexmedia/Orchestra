using Orchestra.Contracts.Mailer;

namespace Orchestra.Component.Mailer.Transport;

public sealed class LogTransportFactory(Action<string>? logger = null, TimeProvider? timeProvider = null)
    : AbstractTransportFactory
{
    protected override IReadOnlyCollection<string> SupportedSchemes { get; } = [MailerConstants.LogScheme];

    public override ITransport Create(Dsn dsn) => new LogTransport(logger, timeProvider);
}