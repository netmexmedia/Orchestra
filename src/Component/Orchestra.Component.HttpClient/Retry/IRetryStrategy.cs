using Orchestra.Contracts.HttpClient;

namespace Orchestra.Component.HttpClient.Retry;

public interface IRetryStrategy
{
    bool ShouldRetry(
        string method,
        string url,
        HttpClientOptions? options,
        int retryCount,
        int? statusCode,
        IReadOnlyDictionary<string, IReadOnlyList<string>>? responseHeaders,
        System.Exception? exception);

    TimeSpan GetDelay(
        int retryCount,
        int? statusCode,
        IReadOnlyDictionary<string, IReadOnlyList<string>>? responseHeaders);
}