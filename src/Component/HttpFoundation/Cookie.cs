using System.Globalization;
using System.Text;
using Orchestra.Component.HttpFoundation.Exception;

namespace Orchestra.Component.HttpFoundation;

public sealed class Cookie
{
    public string Name { get; }
    public string? Value { get; }
    public DateTimeOffset? Expires { get; }
    public TimeSpan? MaxAge { get; }
    public string Path { get; }
    public string? Domain { get; }
    public bool Secure { get; }
    public bool HttpOnly { get; }
    public SameSiteMode? SameSite { get; }
    public bool Partitioned { get; }

    public Cookie(
        string name,
        string? value = null,
        DateTimeOffset? expires = null,
        string path = "/",
        string? domain = null,
        bool secure = false,
        bool httpOnly = true,
        SameSiteMode? sameSite = SameSiteMode.Lax,
        TimeSpan? maxAge = null,
        bool partitioned = false)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new HttpFoundationException("The cookie name cannot be empty.");

        if (name.IndexOfAny(['=', ',', ';', ' ', '\t', '\r', '\n']) >= 0)
            throw new HttpFoundationException($"The cookie name \"{name}\" contains invalid characters.");

        Name = name;
        Value = value;
        Expires = expires;
        MaxAge = maxAge;
        Path = string.IsNullOrEmpty(path) ? "/" : path;
        Domain = string.IsNullOrWhiteSpace(domain) ? null : domain;
        Secure = secure || partitioned;
        HttpOnly = httpOnly;
        SameSite = sameSite;
        Partitioned = partitioned;
    }

    public static Cookie Create(
        string name,
        string? value = null,
        DateTimeOffset? expires = null,
        string path = "/",
        string? domain = null,
        bool secure = false,
        bool httpOnly = true,
        SameSiteMode? sameSite = SameSiteMode.Lax,
        TimeSpan? maxAge = null,
        bool partitioned = false)
        => new(name, value, expires, path, domain, secure, httpOnly, sameSite, maxAge, partitioned);

    public static Cookie Clear(string name, string path = "/", string? domain = null)
        => new(
            name,
            value: string.Empty,
            expires: DateTimeOffset.UnixEpoch,
            path: path,
            domain: domain,
            maxAge: TimeSpan.Zero);

    public string ToHeaderValue()
    {
        var sb = new StringBuilder();
        sb.Append(Name).Append('=').Append(Uri.EscapeDataString(Value ?? string.Empty));

        if (Expires.HasValue)
        {
            sb.Append("; Expires=").Append(Expires.Value.ToUniversalTime().ToString("R", CultureInfo.InvariantCulture));
        }

        if (MaxAge.HasValue)
        {
            sb.Append("; Max-Age=").Append((long)MaxAge.Value.TotalSeconds);
        }

        if (!string.IsNullOrEmpty(Path))
        {
            sb.Append("; Path=").Append(Path);
        }

        if (!string.IsNullOrEmpty(Domain))
        {
            sb.Append("; Domain=").Append(Domain);
        }

        if (Secure)
        {
            sb.Append("; Secure");
        }

        if (HttpOnly)
        {
            sb.Append("; HttpOnly");
        }

        if (SameSite.HasValue)
        {
            sb.Append("; SameSite=").Append(SameSite.Value switch
            {
                SameSiteMode.None => "None",
                SameSiteMode.Lax => "Lax",
                SameSiteMode.Strict => "Strict",
                _ => "Lax"
            });
        }

        if (Partitioned)
        {
            sb.Append("; Partitioned");
        }

        return sb.ToString();
    }

    public override string ToString() => ToHeaderValue();

    public static Cookie Parse(string headerValue)
    {
        if (string.IsNullOrWhiteSpace(headerValue))
            throw new HttpFoundationException("Cannot parse an empty Set-Cookie header.");

        var parts = headerValue.Split(';', StringSplitOptions.TrimEntries);
        var nameValue = parts[0];
        var eqIdx = nameValue.IndexOf('=');
        if (eqIdx <= 0)
            throw new HttpFoundationException($"Malformed Set-Cookie header \"{headerValue}\".");

        var name = nameValue[..eqIdx].Trim();
        var value = Uri.UnescapeDataString(nameValue[(eqIdx + 1)..].Trim());

        DateTimeOffset? expires = null;
        TimeSpan? maxAge = null;
        var path = "/";
        string? domain = null;
        var secure = false;
        var httpOnly = false;
        SameSiteMode? sameSite = null;
        var partitioned = false;

        for (var i = 1; i < parts.Length; i++)
        {
            var part = parts[i];
            if (string.IsNullOrEmpty(part))
                continue;

            var attrEq = part.IndexOf('=');
            var attrName = attrEq >= 0 ? part[..attrEq].Trim() : part;
            var attrVal = attrEq >= 0 ? part[(attrEq + 1)..].Trim() : null;

            if (attrName.Equals("Expires", StringComparison.OrdinalIgnoreCase) &&
                DateTimeOffset.TryParse(attrVal, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var parsedExp))
            {
                expires = parsedExp;
            }
            else if (attrName.Equals("Max-Age", StringComparison.OrdinalIgnoreCase) &&
                     long.TryParse(attrVal, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsedMaxAge))
            {
                maxAge = TimeSpan.FromSeconds(parsedMaxAge);
            }
            else if (attrName.Equals("Path", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrEmpty(attrVal))
            {
                path = attrVal;
            }
            else if (attrName.Equals("Domain", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrEmpty(attrVal))
            {
                domain = attrVal;
            }
            else if (attrName.Equals("Secure", StringComparison.OrdinalIgnoreCase))
            {
                secure = true;
            }
            else if (attrName.Equals("HttpOnly", StringComparison.OrdinalIgnoreCase))
            {
                httpOnly = true;
            }
            else if (attrName.Equals("SameSite", StringComparison.OrdinalIgnoreCase) &&
                     Enum.TryParse<SameSiteMode>(attrVal, ignoreCase: true, out var parsedSameSite))
            {
                sameSite = parsedSameSite;
            }
            else if (attrName.Equals("Partitioned", StringComparison.OrdinalIgnoreCase))
            {
                partitioned = true;
            }
        }

        return new Cookie(name, value, expires, path, domain, secure, httpOnly, sameSite, maxAge, partitioned);
    }
}
