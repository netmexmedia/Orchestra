using System.Globalization;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Orchestra.Component.HttpClient.Exception;
using Orchestra.Contracts.HttpClient;

namespace Orchestra.Component.HttpClient;

internal static partial class HttpClientOptionsResolver
{
    public static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(60);
    public const int DefaultMaxRedirects = 20;

    [GeneratedRegex(@"\{([a-zA-Z0-9_.\-]+)\}", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 500)]
    private static partial Regex UriVarRegex();

    [GeneratedRegex(@"^[A-Z!#$%&'*+\-.^_`|~]+$", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 500)]
    private static partial Regex HttpMethodRegex();

    public static string NormalizeMethod(string method)
    {
        if (string.IsNullOrWhiteSpace(method))
        {
            throw new InvalidArgumentException("HTTP method cannot be empty.", nameof(method));
        }

        var upper = method.Trim().ToUpperInvariant();
        if (!HttpMethodRegex().IsMatch(upper))
        {
            throw new InvalidArgumentException($"Invalid HTTP method \"{method}\".", nameof(method));
        }

        return upper;
    }

    public static Uri ResolveUri(string url, HttpClientOptions options)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            throw new InvalidArgumentException("Request URL cannot be empty.", nameof(url));
        }

        var expandedUrl = ExpandVars(url, options.Vars);
        var expandedBase = options.BaseUri is not null ? ExpandVars(options.BaseUri, options.Vars) : null;

        Uri resolved;
        if (Uri.TryCreate(expandedUrl, UriKind.Absolute, out var absoluteUri))
        {
            resolved = absoluteUri;
        }
        else if (!string.IsNullOrWhiteSpace(expandedBase))
        {
            if (!Uri.TryCreate(expandedBase, UriKind.Absolute, out var baseUri))
            {
                throw new InvalidArgumentException($"Invalid BaseUri \"{expandedBase}\".");
            }

            if (!Uri.TryCreate(baseUri, expandedUrl, out var combined))
            {
                throw new InvalidArgumentException($"Unable to resolve relative URL \"{expandedUrl}\" against BaseUri \"{expandedBase}\".");
            }

            resolved = combined;
        }
        else
        {
            throw new InvalidArgumentException($"Relative URL \"{expandedUrl}\" requires a BaseUri option.");
        }

        if (resolved.Scheme is not ("http" or "https"))
        {
            throw new InvalidArgumentException($"Unsupported URI scheme \"{resolved.Scheme}\". Only http and https are allowed.");
        }

        if (options.Query is { Count: > 0 })
        {
            resolved = AppendQueryParameters(resolved, options.Query);
        }

        return resolved;
    }

    public static string ExpandVars(string template, IReadOnlyDictionary<string, object?>? vars)
    {
        if (vars is null || vars.Count == 0 || !template.Contains('{', StringComparison.Ordinal))
        {
            return template;
        }

        return UriVarRegex().Replace(template, match =>
        {
            var key = match.Groups[1].Value;
            if (!vars.TryGetValue(key, out var raw) || raw is null)
            {
                return match.Value;
            }

            var str = Convert.ToString(raw, CultureInfo.InvariantCulture) ?? string.Empty;
            return Uri.EscapeDataString(str);
        });
    }

    public static Uri AppendQueryParameters(Uri uri, IReadOnlyDictionary<string, object?> query)
    {
        var sb = new StringBuilder();
        var existing = uri.Query;
        if (!string.IsNullOrEmpty(existing))
        {
            sb.Append(existing.TrimStart('?'));
        }

        foreach (var (key, value) in query)
        {
            if (value is null)
            {
                continue;
            }

            if (value is System.Collections.IEnumerable enumerable and not string)
            {
                foreach (var item in enumerable)
                {
                    if (item is null)
                    {
                        continue;
                    }
                    if (sb.Length > 0)
                    {
                        sb.Append('&');
                    }
                    sb.Append(Uri.EscapeDataString(key));
                    sb.Append('=');
                    sb.Append(Uri.EscapeDataString(Convert.ToString(item, CultureInfo.InvariantCulture) ?? string.Empty));
                }
            }
            else
            {
                if (sb.Length > 0)
                {
                    sb.Append('&');
                }
                sb.Append(Uri.EscapeDataString(key));
                sb.Append('=');
                sb.Append(Uri.EscapeDataString(Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty));
            }
        }

        var builder = new UriBuilder(uri)
        {
            Query = sb.ToString()
        };
        return builder.Uri;
    }

    public static HttpRequestMessage BuildRequestMessage(
        string method,
        Uri uri,
        HttpClientOptions options,
        JsonSerializerOptions? jsonOptions = null)
    {
        if (options.Body is not null && options.Json is not null)
        {
            throw new InvalidArgumentException("Options 'Body' and 'Json' cannot be set simultaneously.");
        }

        if (options.AuthBasic is not null && options.AuthBearer is not null)
        {
            throw new InvalidArgumentException("Options 'AuthBasic' and 'AuthBearer' cannot be set simultaneously.");
        }

        var request = new HttpRequestMessage(new HttpMethod(method), uri);
        if (options.HttpVersion is not null)
        {
            request.Version = options.HttpVersion;
            request.VersionPolicy = HttpVersionPolicy.RequestVersionOrLower;
        }

        HttpContent? content = null;
        string? explicitContentType = null;

        if (options.Headers is not null)
        {
            foreach (var (name, values) in options.Headers)
            {
                if (string.Equals(name, "Content-Type", StringComparison.OrdinalIgnoreCase))
                {
                    explicitContentType = values.FirstOrDefault();
                    continue;
                }

                request.Headers.TryAddWithoutValidation(name, values);
            }
        }

        if (!request.Headers.Contains("Authorization"))
        {
            if (!string.IsNullOrEmpty(options.AuthBearer))
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", options.AuthBearer);
            }
            else if (!string.IsNullOrEmpty(options.AuthBasic))
            {
                var token = Convert.ToBase64String(Encoding.UTF8.GetBytes(options.AuthBasic));
                request.Headers.Authorization = new AuthenticationHeaderValue("Basic", token);
            }
        }

        if (options.Json is not null)
        {
            var jsonBytes = JsonSerializer.SerializeToUtf8Bytes(options.Json, jsonOptions ?? JsonSerializerOptions.Web);
            content = new ByteArrayContent(jsonBytes);
            content.Headers.ContentType = MediaTypeHeaderValue.Parse(explicitContentType ?? "application/json; charset=utf-8");
        }
        else if (options.Body is not null)
        {
            content = options.Body switch
            {
                HttpContent hc => hc,
                string s => new StringContent(s, Encoding.UTF8, explicitContentType ?? "text/plain"),
                byte[] bytes => CreateByteContent(bytes, explicitContentType),
                ReadOnlyMemory<byte> mem => CreateByteContent(mem.ToArray(), explicitContentType),
                Stream stream => CreateStreamContent(stream, explicitContentType),
                IEnumerable<KeyValuePair<string, string>> form => new FormUrlEncodedContent(form),
                _ => throw new InvalidArgumentException($"Unsupported Body type '{options.Body.GetType().FullName}'.")
            };
        }

        if (content is not null)
        {
            request.Content = content;
        }

        return request;
    }

    private static ByteArrayContent CreateByteContent(byte[] bytes, string? contentType)
    {
        var content = new ByteArrayContent(bytes);
        if (!string.IsNullOrWhiteSpace(contentType))
        {
            content.Headers.ContentType = MediaTypeHeaderValue.Parse(contentType);
        }
        return content;
    }

    private static StreamContent CreateStreamContent(Stream stream, string? contentType)
    {
        var content = new StreamContent(stream);
        if (!string.IsNullOrWhiteSpace(contentType))
        {
            content.Headers.ContentType = MediaTypeHeaderValue.Parse(contentType);
        }
        return content;
    }
}
