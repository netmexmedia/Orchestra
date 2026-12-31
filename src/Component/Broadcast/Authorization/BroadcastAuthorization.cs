using Orchestra.Component.Broadcast.Exception;
using Orchestra.Component.HttpFoundation;
using Orchestra.Contracts.Broadcast;

namespace Orchestra.Component.Broadcast.Authorization;

public sealed class BroadcastAuthorization : IAuthorization
{
    private readonly IHubRegistry _hubRegistry;
    private readonly IReadOnlyDictionary<string, ITokenFactory> _tokenFactories;
    private readonly TimeSpan? _cookieLifetime;
    private readonly string _sameSite;
    private readonly bool _secure;

    public BroadcastAuthorization(
        IHubRegistry hubRegistry,
        IReadOnlyDictionary<string, ITokenFactory> tokenFactories,
        TimeSpan? cookieLifetime = null,
        string sameSite = "Strict",
        bool secure = true)
    {
        _hubRegistry = hubRegistry ?? throw new InvalidArgumentException("HubRegistry cannot be null.");
        _tokenFactories = tokenFactories ?? throw new InvalidArgumentException("TokenFactories cannot be null.");
        _cookieLifetime = cookieLifetime;
        _sameSite = string.IsNullOrWhiteSpace(sameSite) ? "Strict" : sameSite;
        _secure = secure;
    }

    public BroadcastAuthorization(
        IHub hub,
        ITokenFactory tokenFactory,
        TimeSpan? cookieLifetime = null,
        string sameSite = "Strict",
        bool secure = true)
        : this(
            new Hub.HubRegistry(hub),
            new Dictionary<string, ITokenFactory>(StringComparer.Ordinal)
            {
                [BroadcastConstants.DefaultHubName] = tokenFactory ?? throw new InvalidArgumentException("TokenFactory cannot be null.")
            },
            cookieLifetime,
            sameSite,
            secure)
    {
    }

    public string CreateCookieHeader(
        IReadOnlyList<string>? subscribe = null,
        IReadOnlyDictionary<string, object?>? additionalClaims = null,
        string? hubName = null)
    {
        var resolvedHubName = string.IsNullOrWhiteSpace(hubName) ? _hubRegistry.DefaultHubName : hubName;
        var hub = _hubRegistry.GetHub(resolvedHubName);

        if (!_tokenFactories.TryGetValue(resolvedHubName, out var tokenFactory))
            throw new InvalidArgumentException($"No token factory configured for broadcast hub '{resolvedHubName}'.");

        var jwt = tokenFactory.Create(subscribe, publish: null, additionalClaims);
        var cookiePath = ExtractCookiePath(hub.PublicUrl);

        var parts = new List<string>(6)
        {
            $"{BroadcastConstants.AuthorizationCookieName}={jwt}",
            $"Path={cookiePath}",
            "HttpOnly",
            $"SameSite={_sameSite}"
        };

        if (_secure)
            parts.Add("Secure");

        if (_cookieLifetime is { } ttl)
        {
            var maxAge = Math.Max(0, (int)ttl.TotalSeconds);
            parts.Add($"Max-Age={maxAge}");
        }

        return string.Join("; ", parts);
    }

    public string CreateClearCookieHeader(string? hubName = null)
    {
        var hub = _hubRegistry.GetHub(hubName);
        var cookiePath = ExtractCookiePath(hub.PublicUrl);

        var parts = new List<string>(6)
        {
            $"{BroadcastConstants.AuthorizationCookieName}=",
            $"Path={cookiePath}",
            "Expires=Thu, 01 Jan 1970 00:00:00 GMT",
            "Max-Age=0",
            "HttpOnly",
            $"SameSite={_sameSite}"
        };

        if (_secure)
            parts.Add("Secure");

        return string.Join("; ", parts);
    }

    public string CreateDiscoveryHeader(string? hubName = null)
    {
        var hub = _hubRegistry.GetHub(hubName);
        return $"<{hub.PublicUrl}>; rel=\"{BroadcastConstants.BroadcastLinkRel}\"";
    }

    public void SetCookie(
        Response response,
        IReadOnlyList<string>? subscribe = null,
        IReadOnlyDictionary<string, object?>? additionalClaims = null,
        string? hubName = null)
    {
        ArgumentNullException.ThrowIfNull(response);
        var headerValue = CreateCookieHeader(subscribe, additionalClaims, hubName);
        response.Headers.AddHeader(HttpHeaders.SetCookie, headerValue);
    }

    public void ClearCookie(Response response, string? hubName = null)
    {
        ArgumentNullException.ThrowIfNull(response);
        var headerValue = CreateClearCookieHeader(hubName);
        response.Headers.AddHeader(HttpHeaders.SetCookie, headerValue);
    }

    public void AddDiscoveryHeader(Response response, string? hubName = null)
    {
        ArgumentNullException.ThrowIfNull(response);
        var linkValue = CreateDiscoveryHeader(hubName);
        response.Headers.AddHeader(BroadcastConstants.LinkHeader, linkValue);
    }

    private static string ExtractCookiePath(string publicUrl)
    {
        if (Uri.TryCreate(publicUrl, UriKind.Absolute, out var absoluteUri))
            return string.IsNullOrEmpty(absoluteUri.AbsolutePath) ? "/" : absoluteUri.AbsolutePath;

        var queryIndex = publicUrl.IndexOfAny(['?', '#']);
        var pathOnly = queryIndex >= 0 ? publicUrl[..queryIndex] : publicUrl;
        return string.IsNullOrWhiteSpace(pathOnly) ? "/" : pathOnly;
    }
}
