using System.Collections;
using Orchestra.Component.HttpFoundation;

namespace Orchestra.Component.Webhook;

public sealed class WebhookRequest
{
    public string Method { get; }
    public string Path { get; }
    public string RawBody { get; }
    public IReadOnlyDictionary<string, string> Headers { get; }
    public IReadOnlyDictionary<string, string> Query { get; }
    public string? ClientIp { get; }

    public WebhookRequest(
        string method,
        string path,
        string rawBody,
        IReadOnlyDictionary<string, string>? headers = null,
        IReadOnlyDictionary<string, string>? query = null,
        string? clientIp = null)
    {
        Method = string.IsNullOrWhiteSpace(method) ? HttpMethods.Post : method.ToUpperInvariant();
        Path = string.IsNullOrWhiteSpace(path) ? "/" : path;
        RawBody = rawBody ?? string.Empty;
        Headers = NormalizeDictionary(headers);
        Query = NormalizeDictionary(query);
        ClientIp = clientIp;
    }

    public static WebhookRequest FromHttpRequest(Request request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (key, values) in request.Headers.All())
        {
            var flattened = FlattenHeaderValue(values);
            if (!string.IsNullOrEmpty(flattened))
            {
                headers[key] = flattened;
            }
        }

        var query = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (key, value) in request.Query.All())
        {
            if (value is not null)
            {
                query[key] = value.ToString() ?? string.Empty;
            }
        }

        var path = request.PathInfo;
        var clientIp = request.ClientIp ?? request.Server.Get<string>("REMOTE_ADDR");

        return new WebhookRequest(
            request.Method,
            path,
            request.Content,
            headers,
            query,
            clientIp);
    }

    public string? GetHeader(string name)
        => Headers.TryGetValue(name, out var value) ? value : null;

    private static string? FlattenHeaderValue(object? raw)
    {
        if (raw is null)
        {
            return null;
        }

        if (raw is string single)
        {
            return single;
        }

        if (raw is IEnumerable enumerable)
        {
            var items = new List<string>();
            foreach (var item in enumerable)
            {
                if (item is not null)
                {
                    items.Add(item.ToString() ?? string.Empty);
                }
            }

            return items.Count > 0 ? string.Join(", ", items) : null;
        }

        return raw.ToString();
    }

    private static Dictionary<string, string> NormalizeDictionary(IReadOnlyDictionary<string, string>? source)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (source is null)
        {
            return result;
        }

        foreach (var (key, value) in source)
        {
            if (!string.IsNullOrWhiteSpace(key) && value is not null)
            {
                result[key] = value;
            }
        }

        return result;
    }
}
