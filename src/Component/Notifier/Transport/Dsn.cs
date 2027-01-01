using Orchestra.Component.Notifier.Exception;

namespace Orchestra.Component.Notifier.Transport;

public sealed class Dsn
{
    public string Scheme { get; }
    public string Host { get; }
    public string? User { get; }
    public string? Password { get; }
    public int? Port { get; }
    public string? Path { get; }
    public IReadOnlyDictionary<string, string> Options { get; }
    public string OriginalDsn { get; }

    public Dsn(
        string scheme,
        string host,
        string? user = null,
        string? password = null,
        int? port = null,
        string? path = null,
        IReadOnlyDictionary<string, string>? options = null,
        string? originalDsn = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(scheme);
        Scheme = scheme;
        Host = host ?? string.Empty;
        User = user;
        Password = password;
        Port = port;
        Path = path;
        Options = options ?? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        OriginalDsn = originalDsn ?? $"{scheme}://{host}";
    }

    public string? GetOption(string key, string? defaultValue = null) =>
        Options.TryGetValue(key, out var value) ? value : defaultValue;

    public static Dsn FromString(string dsn)
    {
        if (string.IsNullOrWhiteSpace(dsn))
            throw new IncompleteDsnException("The notifier DSN cannot be empty.", dsn);

        var schemeSep = dsn.IndexOf("://", StringComparison.Ordinal);
        if (schemeSep <= 0)
            throw new IncompleteDsnException($"The notifier DSN \"{dsn}\" must contain a scheme (e.g., \"webhook://...\").", dsn);

        var scheme = dsn[..schemeSep];
        var rest = dsn[(schemeSep + 3)..];

        var options = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var queryIdx = rest.IndexOf('?');
        if (queryIdx >= 0)
        {
            var queryString = rest[(queryIdx + 1)..];
            rest = rest[..queryIdx];
            foreach (var pair in queryString.Split('&', StringSplitOptions.RemoveEmptyEntries))
            {
                var eqIdx = pair.IndexOf('=');
                if (eqIdx >= 0)
                {
                    var key = Uri.UnescapeDataString(pair[..eqIdx]);
                    var val = Uri.UnescapeDataString(pair[(eqIdx + 1)..]);
                    options[key] = val;
                }
                else
                {
                    options[Uri.UnescapeDataString(pair)] = string.Empty;
                }
            }
        }

        string? path = null;
        var pathIdx = rest.IndexOf('/');
        if (pathIdx >= 0)
        {
            path = rest[pathIdx..];
            rest = rest[..pathIdx];
        }

        string? user = null;
        string? password = null;
        var atIdx = rest.LastIndexOf('@');
        if (atIdx >= 0)
        {
            var userInfo = rest[..atIdx];
            rest = rest[(atIdx + 1)..];
            var colonIdx = userInfo.IndexOf(':');
            if (colonIdx >= 0)
            {
                user = Uri.UnescapeDataString(userInfo[..colonIdx]);
                password = Uri.UnescapeDataString(userInfo[(colonIdx + 1)..]);
            }
            else
            {
                user = Uri.UnescapeDataString(userInfo);
            }
        }

        if (string.IsNullOrWhiteSpace(rest))
            throw new IncompleteDsnException($"The notifier DSN \"{dsn}\" is missing a host.", dsn);

        string host;
        int? port = null;
        var portColonIdx = rest.LastIndexOf(':');
        if (portColonIdx > 0 && !rest.EndsWith(']'))
        {
            host = rest[..portColonIdx];
            var portStr = rest[(portColonIdx + 1)..];
            if (!int.TryParse(portStr, System.Globalization.CultureInfo.InvariantCulture, out var parsedPort) || parsedPort is <= 0 or > 65535)
                throw new IncompleteDsnException($"The notifier DSN \"{dsn}\" contains an invalid port \"{portStr}\".", dsn);

            port = parsedPort;
        }
        else
        {
            host = rest;
        }

        return new Dsn(scheme, host, user, password, port, path, options, dsn);
    }

    public override string ToString() => OriginalDsn;
}
