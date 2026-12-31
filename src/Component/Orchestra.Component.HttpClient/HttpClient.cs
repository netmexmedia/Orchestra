using Orchestra.Contracts.HttpClient;

namespace Orchestra.Component.HttpClient;

public static class HttpClient
{
    public static IHttpClient Create(
        HttpClientOptions? defaultOptions = null,
        int maxHostConnections = 6,
        int maxPendingAccepts = 0)
    {
        return new NativeHttpClient(defaultOptions);
    }

    public static IHttpClient CreateForBaseUri(
        string baseUri,
        HttpClientOptions? defaultOptions = null)
    {
        return ScopingHttpClient.ForBaseUri(new NativeHttpClient(), baseUri, defaultOptions);
    }
}