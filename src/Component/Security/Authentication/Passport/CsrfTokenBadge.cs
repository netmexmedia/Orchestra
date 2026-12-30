namespace Orchestra.Component.Security.Authentication.Passport;

public sealed class CsrfTokenBadge(string csrfTokenId, string csrfToken) : IPassportBadge
{
    public string CsrfTokenId { get; } = csrfTokenId;
    public string CsrfToken { get; } = csrfToken;
    public bool IsResolved { get; private set; }

    public void MarkResolved() => IsResolved = true;
}