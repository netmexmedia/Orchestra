using System.Text;
using Orchestra.Component.HttpFoundation;
using Orchestra.Component.Security.Authentication.Token;
using Orchestra.Contracts.Security;
using Orchestra.Contracts.Security.Exception;

namespace Orchestra.Component.Security.Authentication;

public sealed class HttpBasicAuthenticator(
    IUserProvider userProvider,
    IPasswordHasherFactory hasherFactory,
    string realm = "Orchestra Secured Area",
    IPasswordUpgrader? passwordUpgrader = null,
    IUserChecker? userChecker = null) : IAuthenticator, IAuthenticationEntryPoint
{
    private const string BasicPrefix = "Basic ";
    private static readonly string DummyHash =
        new Hasher.Pbkdf2PasswordHasher(iterations: 10_000).Hash("orchestra_dummy_password_timing_guard");

    public bool Supports(Request request)
    {
        var auth = request.Headers.Get<string>(HttpHeaders.Authorization);
        return !string.IsNullOrWhiteSpace(auth) &&
               auth.StartsWith(BasicPrefix, StringComparison.OrdinalIgnoreCase);
    }

    public async Task<IUser> AuthenticateAsync(Request request, CancellationToken cancellationToken = default)
    {
        var auth = request.Headers.Get<string>(HttpHeaders.Authorization)
                   ?? throw new BadCredentialsException("Missing Authorization header.");

        if (!auth.StartsWith(BasicPrefix, StringComparison.OrdinalIgnoreCase))
            throw new BadCredentialsException("Invalid Basic authorization scheme.");

        string decoded;
        try
        {
            var bytes = Convert.FromBase64String(auth[BasicPrefix.Length..].Trim());
            decoded = Encoding.UTF8.GetString(bytes);
        }
        catch (FormatException)
        {
            throw new BadCredentialsException("Malformed Basic authorization credentials.");
        }

        var separatorIndex = decoded.IndexOf(':');
        if (separatorIndex <= 0)
            throw new BadCredentialsException("Invalid Basic authorization format.");

        var username = decoded[..separatorIndex];
        var password = decoded[(separatorIndex + 1)..];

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

    public Task<Response> StartAsync(
        Request request,
        AuthenticationException? authException = null,
        CancellationToken cancellationToken = default)
    {
        var escapedRealm = realm.Replace("\"", "\\\"");
        var response = new Response(authException?.Message ?? "Authentication required.", HttpStatusCodes.Unauthorized);
        response.Headers.Set("WWW-Authenticate", $"Basic realm=\"{escapedRealm}\", charset=\"UTF-8\"");
        return Task.FromResult(response);
    }
}
