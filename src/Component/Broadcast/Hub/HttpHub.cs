using System.Globalization;
using System.Net.Http.Headers;
using Orchestra.Component.Broadcast.Exception;
using Orchestra.Contracts.Broadcast;

namespace Orchestra.Component.Broadcast.Hub;

public sealed class HttpHub : IHub, IDisposable
{
    private readonly HttpMessageInvoker _httpClient;
    private readonly ITokenProvider _tokenProvider;
    private readonly bool _ownsHttpClient;

    public HttpHub(
        string url,
        ITokenProvider tokenProvider,
        string? publicUrl = null,
        HttpMessageInvoker? httpClient = null)
    {
        if (string.IsNullOrWhiteSpace(url))
            throw new InvalidArgumentException("Broadcast hub URL cannot be null or whitespace.");

        Url = url;
        PublicUrl = string.IsNullOrWhiteSpace(publicUrl) ? url : publicUrl;
        _tokenProvider = tokenProvider ?? throw new InvalidArgumentException("TokenProvider cannot be null.");

        if (httpClient is not null)
        {
            _httpClient = httpClient;
            _ownsHttpClient = false;
        }
        else
        {
            _httpClient = new System.Net.Http.HttpClient();
            _ownsHttpClient = true;
        }
    }

    public string Url { get; }

    public string PublicUrl { get; }

    public async Task<string> PublishAsync(Update update, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(update);

        var formPairs = new List<KeyValuePair<string, string>>(update.Topics.Count + 5);
        foreach (var topic in update.Topics)
            formPairs.Add(new KeyValuePair<string, string>("topic", topic));

        formPairs.Add(new KeyValuePair<string, string>("data", update.Data));

        if (update.Private)
            formPairs.Add(new KeyValuePair<string, string>("private", "on"));

        if (!string.IsNullOrEmpty(update.Id))
            formPairs.Add(new KeyValuePair<string, string>("id", update.Id));

        if (!string.IsNullOrEmpty(update.Type))
            formPairs.Add(new KeyValuePair<string, string>("type", update.Type));

        if (update.Retry is { } retry)
            formPairs.Add(new KeyValuePair<string, string>("retry", retry.ToString(CultureInfo.InvariantCulture)));

        var jwt = _tokenProvider.GetJwt();
        if (string.IsNullOrWhiteSpace(jwt))
            throw new RuntimeException("TokenProvider returned an empty JWT for broadcast hub publication.");

        using var request = new HttpRequestMessage(HttpMethod.Post, Url)
        {
            Content = new FormUrlEncodedContent(formPairs)
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", jwt);

        HttpResponseMessage response;
        try
        {
            response = await _httpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);
        }
        catch (System.Exception ex) when (ex is not OperationCanceledException)
        {
            throw new RuntimeException($"Failed to publish update to broadcast hub '{Url}': {ex.Message}", ex);
        }

        using (response)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                throw new RuntimeException(
                    $"Broadcast hub '{Url}' rejected update with HTTP {(int)response.StatusCode} ({response.ReasonPhrase}): {body}");
            }

            return string.IsNullOrWhiteSpace(body)
                ? (update.Id ?? string.Empty)
                : body.Trim();
        }
    }

    public void Dispose()
    {
        if (_ownsHttpClient)
            _httpClient.Dispose();
    }
}
