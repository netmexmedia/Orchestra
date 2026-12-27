namespace Orchestra.Contracts.Security;

public interface ICsrfTokenManager
{
    CsrfToken GetToken(string tokenId);
    CsrfToken RefreshToken(string tokenId);
    bool IsTokenValid(CsrfToken token);
    void RemoveToken(string tokenId);
}