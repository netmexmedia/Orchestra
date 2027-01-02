using Orchestra.Component.Webhook.Exception;
using Orchestra.Contracts.Webhook;

namespace Orchestra.Component.Webhook.Parser;

public sealed class WebhookParserRegistry
{
    public sealed record Registration(IWebhookRequestParser Parser, string Secret);

    private readonly Lock _lock = new();
    private readonly Dictionary<string, Registration> _registrations = new(StringComparer.OrdinalIgnoreCase);
    private readonly Func<string, string?> _environmentLookup;
    private readonly bool _allowDefaultHmacFallback;

    public WebhookParserRegistry(
        IEnumerable<IWebhookRequestParser>? parsers = null,
        IReadOnlyDictionary<string, string>? secrets = null,
        Func<string, string?>? environmentLookup = null,
        bool allowDefaultHmacFallback = true)
    {
        _environmentLookup = environmentLookup ?? Environment.GetEnvironmentVariable;
        _allowDefaultHmacFallback = allowDefaultHmacFallback;

        if (parsers is not null)
        {
            foreach (var parser in parsers)
            {
                var secret = secrets is not null && secrets.TryGetValue(parser.Type, out var configured)
                    ? configured
                    : ResolveSecretFromEnvironment(parser.Type);

                Register(parser, secret);
            }
        }
    }

    public void Register(IWebhookRequestParser parser, string? secret = null)
    {
        ArgumentNullException.ThrowIfNull(parser);

        var resolvedSecret = secret ?? ResolveSecretFromEnvironment(parser.Type);
        lock (_lock)
        {
            _registrations[parser.Type] = new Registration(parser, resolvedSecret);
        }
    }

    public Registration Resolve(string type)
    {
        if (string.IsNullOrWhiteSpace(type))
        {
            throw new WebhookParserNotFoundException(type ?? string.Empty);
        }

        lock (_lock)
        {
            if (_registrations.TryGetValue(type, out var existing))
            {
                return existing;
            }
        }

        if (!_allowDefaultHmacFallback)
        {
            throw new WebhookParserNotFoundException(type);
        }

        var secret = ResolveSecretFromEnvironment(type);
        return new Registration(new HmacWebhookParser(type, allowEmptySecret: false), secret);
    }

    public string ResolveSecretFromEnvironment(string type)
    {
        var normalizedType = type.Trim().Replace('-', '_').ToUpperInvariant();
        return _environmentLookup($"{WebhookConstants.SecretEnvPrefix}{normalizedType}")
               ?? _environmentLookup(WebhookConstants.DefaultSecretEnv)
               ?? string.Empty;
    }
}
