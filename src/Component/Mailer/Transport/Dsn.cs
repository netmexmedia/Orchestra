using System.Globalization;
using Orchestra.Component.Mailer.Exception;

namespace Orchestra.Component.Mailer.Transport;

public sealed class Dsn
{
    public string Scheme { get; }
    public string Host { get; }
    public string? User { get; }
    public string? Password { get; }
    public int? Port { get; }
    public string? Path { get; }
    public IReadOnlyDictionary<string, string> Options { get; }

    public Dsn(
        string scheme,
        string host,
        string? user = null,
        string? password = null,
        int? port = null,
        string? path = null,
        IReadOnlyDictionary<string, string>? options = null)
    {
        if (string.IsNullOrWhiteSpace(scheme))
        {
            throw new IncompleteDsnException("DSN scheme cannot be empty.");
        }

        if (string.IsNullOrWhiteSpace(host))
        {
            throw new IncompleteDsnException($"DSN host cannot be empty for scheme \"{scheme}\".");
        }

        Scheme = scheme.Trim().ToLowerInvariant();
        Host = host.Trim();
        User = user;
        Password = password;
        Port = port;
        Path = path;
        Options = options is not null
            ? new Dictionary<string, string>(options, StringComparer.OrdinalIgnoreCase)
            : new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    }

    public static Dsn FromString(string dsn)
    {
        if (string.IsNullOrWhiteSpace(dsn))
        {
            throw new IncompleteDsnException("The MAILER_DSN cannot be empty.", dsn);
        }

        var trimmed = dsn.Trim();
        var schemeSeparator = trimmed.IndexOf("://", StringComparison.Ordinal);
        if (schemeSeparator <= 0)
        {
            throw new UnsupportedSchemeException(dsn);
        }

        var scheme = trimmed[..schemeSeparator].ToLowerInvariant();
        var remainder = trimmed[(schemeSeparator + 3)..];

        var options = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var queryIndex = remainder.IndexOf('?');
        if (queryIndex >= 0)
        {
            var queryString = remainder[(queryIndex + 1)..];
            remainder = remainder[..queryIndex];
            ParseQueryString(queryString, options);
        }

        string? path = null;
        var pathIndex = remainder.IndexOf('/');
        if (pathIndex >= 0)
        {
            path = remainder[pathIndex..];
            remainder = remainder[..pathIndex];
        }

        string? user = null;
        string? password = null;
        var atIndex = remainder.LastIndexOf('@');
        if (atIndex >= 0)
        {
            var userInfo = remainder[..atIndex];
            remainder = remainder[(atIndex + 1)..];

            var colonIndex = userInfo.IndexOf(':');
            if (colonIndex >= 0)
            {
                user = Uri.UnescapeDataString(userInfo[..colonIndex]);
                password = Uri.UnescapeDataString(userInfo[(colonIndex + 1)..]);
            }
            else
            {
                user = Uri.UnescapeDataString(userInfo);
            }
        }

        if (string.IsNullOrWhiteSpace(remainder))
        {
            throw new IncompleteDsnException($"The MAILER_DSN \"{dsn}\" must contain a host.", dsn);
        }

        string host;
        int? port = null;

        if (remainder.StartsWith('['))
        {
            var closeBracket = remainder.IndexOf(']');
            if (closeBracket < 0)
            {
                throw new IncompleteDsnException($"Invalid IPv6 host in MAILER_DSN \"{dsn}\".", dsn);
            }

            host = remainder[..(closeBracket + 1)];
            if (closeBracket + 1 < remainder.Length)
            {
                if (remainder[closeBracket + 1] != ':')
                {
                    throw new IncompleteDsnException($"Invalid port specification in MAILER_DSN \"{dsn}\".", dsn);
                }

                port = ParsePort(remainder[(closeBracket + 2)..], dsn);
            }
        }
        else
        {
            var portColon = remainder.LastIndexOf(':');
            if (portColon >= 0)
            {
                host = remainder[..portColon];
                port = ParsePort(remainder[(portColon + 1)..], dsn);
            }
            else
            {
                host = remainder;
            }
        }

        if (string.IsNullOrWhiteSpace(host))
        {
            throw new IncompleteDsnException($"The MAILER_DSN \"{dsn}\" must contain a valid host.", dsn);
        }

        return new Dsn(scheme, host, user, password, port, path, options);
    }

    public string? GetOption(string key, string? defaultValue = null) =>
        Options.TryGetValue(key, out var value) ? value : defaultValue;

    public bool GetBoolOption(string key, bool defaultValue = false)
    {
        if (!Options.TryGetValue(key, out var raw) || string.IsNullOrWhiteSpace(raw))
        {
            return defaultValue;
        }

        return raw.Trim().ToLowerInvariant() switch
        {
            "1" or "true" or "yes" or "on" => true,
            "0" or "false" or "no" or "off" => false,
            _ => defaultValue
        };
    }

    public int? GetIntOption(string key, int? defaultValue = null)
    {
        if (!Options.TryGetValue(key, out var raw) || string.IsNullOrWhiteSpace(raw))
        {
            return defaultValue;
        }

        return int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed)
            ? parsed
            : defaultValue;
    }

    private static int ParsePort(string rawPort, string dsn)
    {
        if (!int.TryParse(rawPort, NumberStyles.None, CultureInfo.InvariantCulture, out var port) || port is < 1 or > 65535)
        {
            throw new IncompleteDsnException($"Invalid port \"{rawPort}\" in MAILER_DSN \"{dsn}\".", dsn);
        }

        return port;
    }

    private static void ParseQueryString(string queryString, Dictionary<string, string> target)
    {
        foreach (var pair in queryString.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var eqIndex = pair.IndexOf('=');
            if (eqIndex >= 0)
            {
                var key = Uri.UnescapeDataString(pair[..eqIndex]);
                var value = Uri.UnescapeDataString(pair[(eqIndex + 1)..]);
                if (!string.IsNullOrWhiteSpace(key))
                {
                    target[key] = value;
                }
            }
            else
            {
                var key = Uri.UnescapeDataString(pair);
                if (!string.IsNullOrWhiteSpace(key))
                {
                    target[key] = "1";
                }
            }
        }
    }
}
