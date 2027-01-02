namespace Orchestra.Component.Security.Authentication.Passport;

public sealed class PasswordCredentials(string password) : IPassportBadge
{
    public string Password { get; private set; } = password;
    public bool IsResolved { get; private set; }

    public void MarkResolved()
    {
        IsResolved = true;
        Password = string.Empty;
    }
}