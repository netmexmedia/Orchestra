using Orchestra.Contracts.Mailer;

namespace Orchestra.Component.Mailer.Transport;

public sealed class InMemoryTransportFactory(TimeProvider? timeProvider = null) : AbstractTransportFactory
{
    protected override IReadOnlyCollection<string> SupportedSchemes { get; } = [MailerConstants.InMemoryScheme];

    public override ITransport Create(Dsn dsn) => new InMemoryTransport(timeProvider);
}