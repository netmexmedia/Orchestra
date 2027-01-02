using Orchestra.Component.HttpFoundation;
using Orchestra.Contracts.Security;

namespace Orchestra.Component.Security.Csrf;

public sealed class SameOriginCsrfTokenManager(RequestStack requestStack, string tokenMarker = "same-origin")
    : ICsrfTokenManager
{
    public CsrfToken GetToken(string tokenId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tokenId);
        return new CsrfToken(tokenId, tokenMarker);
    }

    public CsrfToken RefreshToken(string tokenId)
        => GetToken(tokenId);

    public bool IsTokenValid(CsrfToken token)
    {
        var request = requestStack.CurrentRequest;
        if (request is null)
            return false;

        var secFetchSite = request.Headers.Get<string>("Sec-Fetch-Site");
        if (!string.IsNullOrWhiteSpace(secFetchSite))
        {
            return secFetchSite.Equals("same-origin", StringComparison.OrdinalIgnoreCase)
                   || secFetchSite.Equals("none", StringComparison.OrdinalIgnoreCase);
        }

        var expectedOrigin = $"{request.Scheme}://{request.Host}";
        var origin = request.Headers.Get<string>("Origin");
        if (!string.IsNullOrWhiteSpace(origin))
            return origin.Equals(expectedOrigin, StringComparison.OrdinalIgnoreCase);

        var referer = request.Headers.Get<string>("Referer");
        if (!string.IsNullOrWhiteSpace(referer) && Uri.TryCreate(referer, UriKind.Absolute, out var refererUri))
        {
            var refererOrigin = $"{refererUri.Scheme}://{refererUri.Authority}";
            return refererOrigin.Equals(expectedOrigin, StringComparison.OrdinalIgnoreCase);
        }

        return false;
    }

    public void RemoveToken(string tokenId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tokenId);
    }
}