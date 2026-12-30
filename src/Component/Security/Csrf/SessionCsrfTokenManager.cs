using System.Security.Cryptography;
using System.Text;
using Orchestra.Component.HttpFoundation;
using Orchestra.Component.HttpFoundation.Session;
using Orchestra.Contracts.Security;

namespace Orchestra.Component.Security.Csrf;

public sealed class SessionCsrfTokenManager(RequestStack? requestStack = null, ISession? fallbackSession = null)
    : ICsrfTokenManager
{
    private readonly ISession _fallbackSession = fallbackSession ?? new InMemorySession();

    public CsrfToken GetToken(string tokenId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tokenId);

        var session = ResolveSession();
        var key = GetSessionKey(tokenId);

        var existing = session.Get<string>(key);
        if (!string.IsNullOrEmpty(existing))
            return new CsrfToken(tokenId, existing);

        return RefreshToken(tokenId);
    }

    public CsrfToken RefreshToken(string tokenId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tokenId);

        var session = ResolveSession();
        var value = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');

        session.Set(GetSessionKey(tokenId), value);
        return new CsrfToken(tokenId, value);
    }

    public bool IsTokenValid(CsrfToken token)
    {
        if (string.IsNullOrWhiteSpace(token.Id) || string.IsNullOrWhiteSpace(token.Value))
            return false;

        var session = ResolveSession();
        var stored = session.Get<string>(GetSessionKey(token.Id));
        if (string.IsNullOrEmpty(stored))
            return false;

        var expectedBytes = Encoding.UTF8.GetBytes(stored);
        var providedBytes = Encoding.UTF8.GetBytes(token.Value);

        return expectedBytes.Length == providedBytes.Length &&
               CryptographicOperations.FixedTimeEquals(expectedBytes, providedBytes);
    }

    public void RemoveToken(string tokenId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tokenId);
        ResolveSession().Remove(GetSessionKey(tokenId));
    }

    private ISession ResolveSession()
        => requestStack?.CurrentRequest?.Session ?? _fallbackSession;

    private static string GetSessionKey(string tokenId)
        => $"{SecurityKeys.CsrfSessionPrefix}{tokenId}";
}
