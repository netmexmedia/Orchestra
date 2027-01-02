using System.Net;
using System.Text.Json;
using Orchestra.Contracts.HttpClient;
using Orchestra.Contracts.Service;

namespace Orchestra.Component.HttpClient;

public sealed class NativeHttpClient : IHttpClient, IResettable, IDisposable
{
    private readonly HttpMessageInvoker _invoker;
    private readonly bool _ownsInvoker;
    private readonly HttpClientOptions _defaultOptions;
    private readonly JsonSerializerOptions _jsonOptions;

    public NativeHttpClient(
        HttpClientOptions? defaultOptions = null,
        HttpMessageHandler? handler = null,
        bool disposeHandler = true,
        JsonSerializerOptions? jsonOptions = null)
    {
        _defaultOptions = defaultOptions ?? new HttpClientOptions();
        _jsonOptions = jsonOptions ?? JsonSerializerOptions.Web;

        if (handler is not null)
        {
            _invoker = new HttpMessageInvoker(handler, disposeHandler);
            _ownsInvoker = true;
        }
        else
        {
            _invoker = new HttpMessageInvoker(CreateDefaultHandler(_defaultOptions), disposeHandler: true);
            _ownsInvoker = true;
        }
    }

    private NativeHttpClient(
        HttpMessageInvoker sharedInvoker,
        HttpClientOptions mergedOptions,
        JsonSerializerOptions jsonOptions)
    {
        _invoker = sharedInvoker;
        _ownsInvoker = false;
        _defaultOptions = mergedOptions;
        _jsonOptions = jsonOptions;
    }

    public Task<IResponse> RequestAsync(
        string method,
        string url,
        HttpClientOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        var normalizedMethod = HttpClientOptionsResolver.NormalizeMethod(method);
        var effective = _defaultOptions.MergeWith(options);
        var uri = HttpClientOptionsResolver.ResolveUri(url, effective);

        IResponse response = new NativeHttpResponse(
            _invoker,
            normalizedMethod,
            uri,
            effective,
            _jsonOptions,
            cancellationToken);

        return Task.FromResult(response);
    }

    public IResponseStream Stream(IEnumerable<IResponse> responses, TimeSpan? timeout = null)
        => new ResponseStream(responses, timeout);

    public IHttpClient WithOptions(HttpClientOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        return new NativeHttpClient(_invoker, _defaultOptions.MergeWith(options), _jsonOptions);
    }

    public void Reset()
    {
        // Stateless connection pool managed by SocketsHttpHandler; no per-request state retained.
    }

    public void Dispose()
    {
        if (_ownsInvoker)
        {
            _invoker.Dispose();
        }
    }

    private static SocketsHttpHandler CreateDefaultHandler(HttpClientOptions options)
    {
        var handler = new SocketsHttpHandler
        {
            AllowAutoRedirect = false,
            AutomaticDecompression = DecompressionMethods.All,
            PooledConnectionLifetime = TimeSpan.FromMinutes(2),
            UseCookies = false,
        };

        if (options.Proxy is not null)
        {
            handler.Proxy = options.Proxy;
            handler.UseProxy = true;
        }

        if (options.VerifyPeer == false || options.VerifyHost == false)
        {
            handler.SslOptions.RemoteCertificateValidationCallback = static (_, _, _, _) => true;
        }

        return handler;
    }
}
