using Orchestra.Component.Mailer.Exception;
using Orchestra.Contracts.Mailer;

namespace Orchestra.Component.Mailer.Transport;

public sealed class Transport(IEnumerable<ITransportFactory> factories) : ITransportFactory
{
    private readonly List<ITransportFactory> _factories = [.. factories ?? throw new ArgumentNullException(nameof(factories))];

    public static IEnumerable<ITransportFactory> GetDefaultFactories(
        Action<string>? logger = null,
        TimeProvider? timeProvider = null) =>
    [
        new NullTransportFactory(timeProvider),
        new LogTransportFactory(logger, timeProvider),
        new InMemoryTransportFactory(timeProvider),
        new SmtpTransportFactory(timeProvider)
    ];

    public static ITransport FromDsn(
        string dsn,
        IEnumerable<ITransportFactory>? factories = null,
        Action<string>? logger = null,
        TimeProvider? timeProvider = null)
    {
        var composite = new Transport(factories ?? GetDefaultFactories(logger, timeProvider));
        return composite.Create(dsn);
    }

    public static ITransport FromDsns(
        IReadOnlyDictionary<string, string> dsns,
        IEnumerable<ITransportFactory>? factories = null,
        Action<string>? logger = null,
        TimeProvider? timeProvider = null)
    {
        ArgumentNullException.ThrowIfNull(dsns);
        if (dsns.Count == 0)
        {
            throw new LogicException("At least one transport DSN must be provided.");
        }

        var composite = new Transport(factories ?? GetDefaultFactories(logger, timeProvider));
        var resolved = dsns.ToDictionary(kvp => kvp.Key, kvp => composite.Create(kvp.Value), StringComparer.OrdinalIgnoreCase);
        return new Transports(resolved);
    }

    public ITransport Create(string dsn)
    {
        if (string.IsNullOrWhiteSpace(dsn))
        {
            throw new IncompleteDsnException("The MAILER_DSN cannot be empty.", dsn);
        }

        var trimmed = dsn.Trim();

        if (TryParseCompositeExpression(trimmed, "failover", out var failoverItems))
        {
            return new FailoverTransport(failoverItems.Select(Create));
        }

        if (TryParseCompositeExpression(trimmed, "roundrobin", out var roundRobinItems))
        {
            return new RoundRobinTransport(roundRobinItems.Select(Create));
        }

        var supported = new List<string>();
        foreach (var factory in _factories)
        {
            if (factory.Supports(trimmed))
            {
                return factory.Create(trimmed);
            }
        }

        throw new UnsupportedSchemeException(dsn, supported);
    }

    public bool Supports(string dsn)
    {
        if (string.IsNullOrWhiteSpace(dsn))
        {
            return false;
        }

        var trimmed = dsn.Trim();
        if (TryParseCompositeExpression(trimmed, "failover", out var failoverItems))
        {
            return failoverItems.All(Supports);
        }

        if (TryParseCompositeExpression(trimmed, "roundrobin", out var roundRobinItems))
        {
            return roundRobinItems.All(Supports);
        }

        return _factories.Any(f => f.Supports(trimmed));
    }

    private static bool TryParseCompositeExpression(string expression, string keyword, out List<string> items)
    {
        items = [];
        if (!expression.StartsWith(keyword, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var rest = expression[keyword.Length..].TrimStart();
        if (!rest.StartsWith('(') || !rest.EndsWith(')'))
        {
            return false;
        }

        var inner = rest[1..^1].Trim();
        if (string.IsNullOrEmpty(inner))
        {
            throw new IncompleteDsnException($"Composite transport \"{keyword}()\" requires at least one DSN.", expression);
        }

        var depth = 0;
        var tokenStart = 0;
        for (var i = 0; i < inner.Length; i++)
        {
            var ch = inner[i];
            if (ch == '(')
            {
                depth++;
            }
            else if (ch == ')')
            {
                depth--;
                if (depth < 0)
                {
                    throw new IncompleteDsnException($"Unbalanced parentheses in DSN \"{expression}\".", expression);
                }
            }
            else if (char.IsWhiteSpace(ch) && depth == 0)
            {
                if (i > tokenStart)
                {
                    items.Add(inner[tokenStart..i]);
                }

                tokenStart = i + 1;
            }
        }

        if (depth != 0)
        {
            throw new IncompleteDsnException($"Unbalanced parentheses in DSN \"{expression}\".", expression);
        }

        if (tokenStart < inner.Length)
        {
            items.Add(inner[tokenStart..]);
        }

        return items.Count > 0;
    }
}
