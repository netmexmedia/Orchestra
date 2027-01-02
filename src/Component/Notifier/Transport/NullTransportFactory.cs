using Orchestra.Contracts.Notifier;

namespace Orchestra.Component.Notifier.Transport;

public sealed class NullTransportFactory : AbstractTransportFactory
{
    protected override IReadOnlyList<string> SupportedSchemes { get; } = ["null"];

    protected override ITransport CreateFromDsn(Dsn dsn) => new NullTransport();
}