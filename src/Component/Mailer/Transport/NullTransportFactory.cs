using Orchestra.Contracts.Mailer;

namespace Orchestra.Component.Mailer.Transport;

public sealed class NullTransportFactory(TimeProvider? timeProvider = null) : AbstractTransportFactory
{
    protected override IReadOnlyCollection<string> SupportedSchemes { get; } = [MailerConstants.NullScheme];

    public override ITransport Create(Dsn dsn) => new NullTransport(timeProvider);
}