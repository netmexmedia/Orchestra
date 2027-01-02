namespace Orchestra.Contracts.HttpClient;

public interface IHttpClient
{
    Task<IResponse> RequestAsync(
        string method,
        string url,
        HttpClientOptions? options = null,
        CancellationToken cancellationToken = default);

    IResponseStream Stream(
        IEnumerable<IResponse> responses,
        TimeSpan? timeout = null);

    IHttpClient WithOptions(HttpClientOptions options);
}