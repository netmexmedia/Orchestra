using Orchestra.Component.HttpFoundation;
using System.Text.Json;
using Orchestra.Contracts.HttpKernel;

namespace Orchestra.Tests.Fixtures;

public class KernelBrowser(IHttpKernel kernel)
{
    public Response? LastResponse { get; private set; }

    public Task<Response> RequestAsync(
        string method,
        string path,
        object? jsonBody = null,
        IDictionary<string, string>? headers = null)
    {
        var queryDict = new Dictionary<string, object?>();
        var pathInfo = path;

        var queryIndex = path.IndexOf('?');
        if (queryIndex >= 0)
        {
            pathInfo = path[..queryIndex];
            var queryString = path[(queryIndex + 1)..];
            foreach (var pair in queryString.Split('&', StringSplitOptions.RemoveEmptyEntries))
            {
                var kv = pair.Split('=', 2);
                queryDict[Uri.UnescapeDataString(kv[0])] = kv.Length > 1 ? Uri.UnescapeDataString(kv[1]) : "";
            }
        }

        var headerDict = headers?.ToDictionary(k => k.Key, v => (object?)v.Value)
                         ?? new Dictionary<string, object?>();

        var content = jsonBody is not null
            ? JsonSerializer.Serialize(jsonBody)
            : string.Empty;

        var request = new Request
        {
            Method = method.ToUpperInvariant(),
            PathInfo = pathInfo,
            Content = content,
            Query = new ParameterBag(queryDict),
            Headers = new ParameterBag(headerDict)
        };

        return SendAsync(request);
    }

    private async Task<Response> SendAsync(Request request)
    {
        LastResponse = await kernel.HandleAsync(request);
        return LastResponse;
    }

    public JsonDocument GetJsonResponse()
    {
        if (LastResponse is null)
            throw new InvalidOperationException("No request has been executed yet.");

        return JsonDocument.Parse(LastResponse.Content);
    }
}
