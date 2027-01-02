using System.Text.Json;
using Orchestra.Component.HttpFoundation;
using Orchestra.Component.Security.Authentication.Token;
using Orchestra.Contracts.Security;
using Orchestra.Contracts.Security.Exception;

namespace Orchestra.Component.Security.Authentication;

public sealed class JsonLoginAuthenticator(
    IUserProvider userProvider,
    IPasswordHasherFactory hasherFactory,
    string checkPath = "/api/login",
    string usernamePath = "username",
    string passwordPath = "password",
    IPasswordUpgrader? passwordUpgrader = null,
    IUserChecker? userChecker = null) : IAuthenticator
{
    private static readonly string DummyHash =
        new Hasher.Pbkdf2PasswordHasher(iterations: 10_000).Hash("orchestra_dummy_password_timing_guard");

    public bool Supports(Request request)
        => request.IsMethod(HttpMethods.Post)
           && string.Equals(request.PathInfo, checkPath, StringComparison.OrdinalIgnoreCase)
           && request.GetContentType().Contains("application/json", StringComparison.OrdinalIgnoreCase);

    public async Task<IUser> AuthenticateAsync(Request request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Content))
            throw new BadCredentialsException("Invalid JSON login request body.");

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
            throw new BadCredentialsException("Malformed JSON login payload.");
        }

        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrEmpty(password))
            throw new BadCredentialsException("Missing credentials in JSON login payload.");

        var user = await userProvider.LoadUserByIdentifierAsync(username, cancellationToken);
        if (user is null)
        {
            hasherFactory.GetPasswordHasher(typeof(IUser)).Verify(DummyHash, password);
            throw new BadCredentialsException("Invalid credentials.");
        }

        userChecker?.CheckPreAuth(user);

        if (user is not IPasswordAuthenticatedUser pwdUser || string.IsNullOrEmpty(pwdUser.Password))
        {
            hasherFactory.GetPasswordHasher(user).Verify(DummyHash, password);
            throw new BadCredentialsException("User does not support password authentication.");
        }

        var hasher = hasherFactory.GetPasswordHasher(user);
        if (!hasher.Verify(pwdUser.Password, password))
            throw new BadCredentialsException("Invalid credentials.");

        if (passwordUpgrader is not null && hasher.NeedsRehash(pwdUser.Password))
        {
            var newHash = hasher.Hash(password);
            await passwordUpgrader.UpgradePasswordAsync(pwdUser, newHash, cancellationToken);
        }

        userChecker?.CheckPostAuth(user);
        return user;
    }

    public IToken CreateToken(IUser user, string firewallName)
        => new UsernamePasswordToken(user, firewallName, user.Roles);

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
