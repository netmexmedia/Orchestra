using Orchestra.Contracts.HttpClient;

namespace Orchestra.Component.HttpClient;

public static class HttpClientExtensions
{
    public static Task<IResponse> GetAsync(
        this IHttpClient client,
        string url,
        HttpClientOptions? options = null,
        CancellationToken cancellationToken = default)
        => client.RequestAsync("GET", url, options, cancellationToken);

    public static Task<IResponse> PostAsync(
        this IHttpClient client,
        string url,
        HttpClientOptions? options = null,
        CancellationToken cancellationToken = default)
        => client.RequestAsync("POST", url, options, cancellationToken);

    public static Task<IResponse> PutAsync(
        this IHttpClient client,
        string url,
        HttpClientOptions? options = null,
        CancellationToken cancellationToken = default)
        => client.RequestAsync("PUT", url, options, cancellationToken);

    public static Task<IResponse> PatchAsync(
        this IHttpClient client,
        string url,
        HttpClientOptions? options = null,
        CancellationToken cancellationToken = default)
        => client.RequestAsync("PATCH", url, options, cancellationToken);

    public static Task<IResponse> DeleteAsync(
        this IHttpClient client,
        string url,
        HttpClientOptions? options = null,
        CancellationToken cancellationToken = default)
        => client.RequestAsync("DELETE", url, options, cancellationToken);

    public static Task<IResponse> HeadAsync(
        this IHttpClient client,
        string url,
        HttpClientOptions? options = null,
        CancellationToken cancellationToken = default)
        => client.RequestAsync("HEAD", url, options, cancellationToken);
}