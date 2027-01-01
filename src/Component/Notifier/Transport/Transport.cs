using Orchestra.Component.Notifier.Exception;
using Orchestra.Contracts.Notifier;

namespace Orchestra.Component.Notifier.Transport;

public sealed class Transport
{
    private readonly IReadOnlyList<ITransportFactory> _factories;

    public Transport(IEnumerable<ITransportFactory>? factories = null)
    {
        _factories = factories?.ToList() ?? GetDefaultFactories();
    }

    public static IReadOnlyList<ITransportFactory> GetDefaultFactories() =>
    [
        new NullTransportFactory(),
        new InMemoryTransportFactory(),
        new WebhookTransportFactory()
    ];

    public static ITransport FromDsn(string dsn, IEnumerable<ITransportFactory>? factories = null) =>
        new Transport(factories).FromString(dsn);

    public ITransport FromString(string dsn)
    {
        if (string.IsNullOrWhiteSpace(dsn))
            throw new IncompleteDsnException("The notifier DSN cannot be empty.", dsn);

        var trimmed = dsn.Trim();

        if (trimmed.StartsWith("failover(", StringComparison.OrdinalIgnoreCase) && trimmed.EndsWith(')'))
        {
            var inner = trimmed[9..^1];
            var parts = SplitTopLevel(inner, "||");
            return new FailoverTransport(parts.Select(FromString));
        }

        if (trimmed.StartsWith("roundrobin(", StringComparison.OrdinalIgnoreCase) && trimmed.EndsWith(')'))
        {
            var inner = trimmed[11..^1];
            var parts = SplitTopLevel(inner, "&&");
            return new RoundRobinTransport(parts.Select(FromString));
        }

        foreach (var factory in _factories)
        {
            if (factory.Supports(trimmed))
                return factory.Create(trimmed);
        }

        throw new UnsupportedSchemeException(trimmed);
    }

    private static List<string> SplitTopLevel(string input, string delimiter)
    {
        var parts = new List<string>();
        var depth = 0;
        var start = 0;

        for (var i = 0; i < input.Length; i++)
        {
            if (input[i] == '(')
                depth++;
            else if (input[i] == ')')
                depth--;
            else if (depth == 0 && i + delimiter.Length <= input.Length &&
                     string.Compare(input, i, delimiter, 0, delimiter.Length, StringComparison.Ordinal) == 0)
            {
                parts.Add(input[start..i].Trim());
                i += delimiter.Length - 1;
                start = i + 1;
            }
        }

        parts.Add(input[start..].Trim());
        return parts.Where(p => p.Length > 0).ToList();
    }
}
