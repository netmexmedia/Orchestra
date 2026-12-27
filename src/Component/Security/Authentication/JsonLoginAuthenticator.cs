using System.Text.Json;
using Orchestra.Component.HttpFoundation;
using Orchestra.Contracts.Security;

namespace Orchestra.Component.Security.Authentication;

public sealed class JsonLoginAuthenticator(
    IUserProvider userProvider,
    IPasswordHasherFactory hasherFactory,
    string checkPath = "/api/login",
    string usernamePath = "username",
    string passwordPath = "password",
    IPasswordUpgrader? passwordUpgrader = null) : IAuthenticator
{
    public bool Supports(Request request)
        => request.IsMethod(HttpMethods.Post)
           && string.Equals(request.PathInfo, checkPath, StringComparison.OrdinalIgnoreCase)
           && request.GetContentType().Contains("application/json", StringComparison.OrdinalIgnoreCase);

    public async Task<IUser> AuthenticateAsync(Request request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Content))
            throw new AuthenticationException("Invalid JSON login request body.");

        string? username;
        string? password;

        try
        {
            using var doc = JsonDocument.Parse(request.Content);
            username = ExtractJsonPath(doc.RootElement, usernamePath);
            password = ExtractJsonPath(doc.RootElement, passwordPath);
        }
        catch (JsonException)
        {
            throw new AuthenticationException("Malformed JSON login payload.");
        }

        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrEmpty(password))
            throw new AuthenticationException("Missing credentials in JSON login payload.");

        var user = await userProvider.LoadUserByIdentifierAsync(username, cancellationToken)
                   ?? throw new AuthenticationException("Invalid credentials.");

        if (user is not IPasswordAuthenticatedUser pwdUser || string.IsNullOrEmpty(pwdUser.Password))
            throw new AuthenticationException("User does not support password authentication.");

        var hasher = hasherFactory.GetPasswordHasher(user);
        if (!hasher.Verify(pwdUser.Password, password))
            throw new AuthenticationException("Invalid credentials.");

        if (passwordUpgrader is not null && hasher.NeedsRehash(pwdUser.Password))
        {
            var newHash = hasher.Hash(password);
            await passwordUpgrader.UpgradePasswordAsync(pwdUser, newHash, cancellationToken);
        }

        return user;
    }

    private static string? ExtractJsonPath(JsonElement root, string path)
    {
        var current = root;
        foreach (var segment in path.Split('.'))
        {
            if (current.ValueKind != JsonValueKind.Object)
                return null;

            var matched = false;
            foreach (var prop in current.EnumerateObject())
            {
                if (prop.Name.Equals(segment, StringComparison.OrdinalIgnoreCase))
                {
                    current = prop.Value;
                    matched = true;
                    break;
                }
            }

            if (!matched)
                return null;
        }

        return current.ValueKind == JsonValueKind.String ? current.GetString() : current.ToString();
    }
}
