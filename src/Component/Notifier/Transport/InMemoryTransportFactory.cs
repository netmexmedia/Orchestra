using Orchestra.Contracts.Notifier;

namespace Orchestra.Component.Notifier.Transport;

public sealed class InMemoryTransportFactory : AbstractTransportFactory
{
    protected override IReadOnlyList<string> SupportedSchemes { get; } = ["inmemory"];

    protected override ITransport CreateFromDsn(Dsn dsn) => new InMemoryTransport();
}