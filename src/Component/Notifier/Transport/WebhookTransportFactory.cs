using System.Globalization;
using Orchestra.Contracts.Notifier;

namespace Orchestra.Component.Notifier.Transport;

public sealed class WebhookTransportFactory(HttpClient? httpClient = null) : AbstractTransportFactory
{
    protected override IReadOnlyList<string> SupportedSchemes { get; } = ["webhook", "slack", "discord", "teams"];

    protected override ITransport CreateFromDsn(Dsn dsn)
    {
        var protocol = dsn.GetOption("scheme") ?? "https";
        var portPart = dsn.Port.HasValue ? $":{dsn.Port.Value.ToString(CultureInfo.InvariantCulture)}" : string.Empty;
        var pathPart = dsn.Path ?? string.Empty;
        var url = $"{protocol}://{dsn.Host}{portPart}{pathPart}";
        var token = dsn.Password ?? dsn.User ?? dsn.GetOption("token");

        return new WebhookTransport(url, token, httpClient);
    }
}