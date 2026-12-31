using Orchestra.Contracts.HttpClient;
using Orchestra.Contracts.Service;

namespace Orchestra.Component.HttpClient;

public sealed class TraceableHttpClient : IHttpClient, IResettable
{
    private readonly IHttpClient _inner;
    private readonly Lock _lock = new();
    private readonly List<HttpTraceEntry> _tracedRequests = new();

    public TraceableHttpClient(IHttpClient inner)
    {
        _inner = inner ?? throw new ArgumentNullException(nameof(inner));
    }

    public IReadOnlyList<HttpTraceEntry> TracedRequests
    {
        get
        {
            lock (_lock)
            {
                return _tracedRequests.ToArray();
            }
        }
    }

    public async Task<IResponse> RequestAsync(
        string method,
        string url,
        HttpClientOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        var startedAt = DateTimeOffset.UtcNow;
        var response = await _inner.RequestAsync(method, url, options, cancellationToken).ConfigureAwait(false);
        var resolvedUrl = response.GetInfo("url")?.ToString() ?? url;

        lock (_lock)
        {
            _tracedRequests.Add(new HttpTraceEntry(method.ToUpperInvariant(), resolvedUrl, options, response, startedAt));
        }

        return response;
    }

    public IResponseStream Stream(IEnumerable<IResponse> responses, TimeSpan? timeout = null)
        => _inner.Stream(responses, timeout);

    public IHttpClient WithOptions(HttpClientOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        return new TraceableHttpClient(_inner.WithOptions(options));
    }

    public void Reset()
    {
        lock (_lock)
        {
            _tracedRequests.Clear();
        }

        if (_inner is IResettable resettable)
        {
            resettable.Reset();
        }
    }
}