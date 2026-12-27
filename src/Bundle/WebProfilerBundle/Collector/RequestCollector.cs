using Orchestra.Component.HttpFoundation;

namespace Orchestra.Bundle.WebProfilerBundle.Collector;

public sealed class RequestCollector : IDataCollector
{
    private Dictionary<string, object?> _data = new(StringComparer.Ordinal);

    public string Name => "request";
    public string Label => "Request / Response";

    public void Collect(Request request, Response response, System.Exception? exception = null)
    {
        var durationMs = request.Attributes.Get<double>("_profiler.duration_ms");
        var route = request.Attributes.Get<string>("_route") ?? "(none)";
        var controller = request.Attributes.Get<string>("_profiler.controller") ?? "(none)";

        _data = new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["method"] = request.Method,
            ["path"] = request.PathInfo,
            ["route"] = route,
            ["controller"] = controller,
            ["status_code"] = response.StatusCode,
            ["duration_ms"] = durationMs,
            ["client_ip"] = request.ClientIp ?? "127.0.0.1",
            ["session_id"] = request.Session?.Id ?? "(none)",
            ["request_headers"] = request.Headers.All().ToDictionary(k => k.Key, v => v.Value?.ToString() ?? string.Empty),
            ["query_params"] = request.Query.All().ToDictionary(k => k.Key, v => v.Value?.ToString() ?? string.Empty),
            ["post_params"] = request.Post.All().ToDictionary(k => k.Key, v => v.Value?.ToString() ?? string.Empty),
            ["response_headers"] = response.Headers.All().ToDictionary(k => k.Key, v => v.Value?.ToString() ?? string.Empty),
            ["response_cookies"] = response.Cookies.Select(c => c.ToHeaderValue()).ToList()
        };
    }

    public IReadOnlyDictionary<string, object?> GetData() => _data;

    public void Reset() => _data = new Dictionary<string, object?>(StringComparer.Ordinal);
}