using Orchestra.Component.HttpClient.Exception;
using Orchestra.Component.HttpClient.Retry;
using Orchestra.Contracts.HttpClient;
using Orchestra.Contracts.HttpClient.Exception;

namespace Orchestra.Component.HttpClient;

public sealed class RetryableHttpClient : IHttpClient
{
    private readonly IHttpClient _inner;
    private readonly IRetryStrategy _strategy;
    private readonly int _maxRetries;
    private readonly Func<TimeSpan, CancellationToken, Task> _delayFunc;

    public RetryableHttpClient(
        IHttpClient inner,
        IRetryStrategy? strategy = null,
        int maxRetries = 3,
        Func<TimeSpan, CancellationToken, Task>? delayFunc = null)
    {
        _inner = inner ?? throw new ArgumentNullException(nameof(inner));
        if (maxRetries < 0)
        {
            throw new InvalidArgumentException("maxRetries must be >= 0.", nameof(maxRetries));
        }

        _strategy = strategy ?? new GenericRetryStrategy();
        _maxRetries = maxRetries;
        _delayFunc = delayFunc ?? (static (d, ct) => d > TimeSpan.Zero ? Task.Delay(d, ct) : Task.CompletedTask);
    }

    public async Task<IResponse> RequestAsync(
        string method,
        string url,
        HttpClientOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        var normalizedMethod = HttpClientOptionsResolver.NormalizeMethod(method);
        var attempt = 0;

        while (true)
        {
            IResponse? response = null;
            int? statusCode = null;
            IReadOnlyDictionary<string, IReadOnlyList<string>>? headers = null;
            System.Exception? failure = null;

            try
            {
                response = await _inner.RequestAsync(normalizedMethod, url, options, cancellationToken).ConfigureAwait(false);
                statusCode = await response.GetStatusCodeAsync(cancellationToken).ConfigureAwait(false);
                headers = await response.GetHeadersAsync(throwOnError: false, cancellationToken).ConfigureAwait(false);

                if (statusCode is < 300)
                {
                    return response;
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                response?.Dispose();
                throw;
            }
            catch (System.Exception ex) when (ex is ITransportException)
            {
                failure = ex;
            }

            attempt++;
            if (attempt > _maxRetries ||
                !_strategy.ShouldRetry(normalizedMethod, url, options, attempt, statusCode, headers, failure))
            {
                if (response is not null)
                {
                    return response;
                }

                System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure!).Throw();
            }

            response?.Dispose();
            var delay = _strategy.GetDelay(attempt, statusCode, headers);
            await _delayFunc(delay, cancellationToken).ConfigureAwait(false);
        }
    }

    public IResponseStream Stream(IEnumerable<IResponse> responses, TimeSpan? timeout = null)
        => _inner.Stream(responses, timeout);

    public IHttpClient WithOptions(HttpClientOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        return new RetryableHttpClient(_inner.WithOptions(options), _strategy, _maxRetries, _delayFunc);
    }
}
