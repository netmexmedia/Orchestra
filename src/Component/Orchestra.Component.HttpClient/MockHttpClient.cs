using Orchestra.Component.HttpClient.Exception;
using Orchestra.Contracts.HttpClient;

namespace Orchestra.Component.HttpClient;

public sealed class MockHttpClient : IHttpClient
{
    public delegate IResponse ResponseFactory(string method, string url, HttpClientOptions options);

    private readonly ResponseFactory _factory;
    private readonly HttpClientOptions _defaultOptions;
    private readonly Lock _lock = new();
    private readonly List<(string Method, string Url, HttpClientOptions Options)> _requests = new();

    public int RequestsCount
    {
        get
        {
            lock (_lock)
            {
                return _requests.Count;
            }
        }
    }

    public IReadOnlyList<(string Method, string Url, HttpClientOptions Options)> Requests
    {
        get
        {
            lock (_lock)
            {
                return _requests.ToArray();
            }
        }
    }

    public MockHttpClient(ResponseFactory responseFactory, string? baseUri = null)
    {
        _factory = responseFactory ?? throw new ArgumentNullException(nameof(responseFactory));
        _defaultOptions = baseUri is not null ? new HttpClientOptions { BaseUri = baseUri } : new HttpClientOptions();
    }

    public MockHttpClient(IEnumerable<IResponse> responses, string? baseUri = null)
    {
        ArgumentNullException.ThrowIfNull(responses);
        var queue = new Queue<IResponse>(responses);
        var queueLock = new Lock();

        _factory = (method, url, _) =>
        {
            lock (queueLock)
            {
                if (queue.Count == 0)
                {
                    throw new TransportException($"MockHttpClient response queue exhausted on {method} \"{url}\".");
                }
                return queue.Dequeue();
            }
        };
        _defaultOptions = baseUri is not null ? new HttpClientOptions { BaseUri = baseUri } : new HttpClientOptions();
    }

    public MockHttpClient(IResponse singleResponse, string? baseUri = null)
    {
        ArgumentNullException.ThrowIfNull(singleResponse);
        _factory = (_, _, _) => singleResponse;
        _defaultOptions = baseUri is not null ? new HttpClientOptions { BaseUri = baseUri } : new HttpClientOptions();
    }

    private MockHttpClient(ResponseFactory factory, HttpClientOptions defaultOptions)
    {
        _factory = factory;
        _defaultOptions = defaultOptions;
    }

    public Task<IResponse> RequestAsync(
        string method,
        string url,
        HttpClientOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var normalizedMethod = HttpClientOptionsResolver.NormalizeMethod(method);
        var effective = _defaultOptions.MergeWith(options);
        var resolvedUri = HttpClientOptionsResolver.ResolveUri(url, effective);
        var resolvedUrl = resolvedUri.ToString();

        lock (_lock)
        {
            _requests.Add((normalizedMethod, resolvedUrl, effective));
        }

        var response = _factory(normalizedMethod, resolvedUrl, effective);
        if (response is MockResponse mock)
        {
            mock.BindRequestContext(normalizedMethod, resolvedUrl, effective.UserData);
        }

        return Task.FromResult(response);
    }

    public IResponseStream Stream(IEnumerable<IResponse> responses, TimeSpan? timeout = null)
        => new ResponseStream(responses, timeout);

    public IHttpClient WithOptions(HttpClientOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        return new MockHttpClient(_factory, _defaultOptions.MergeWith(options));
    }
}
