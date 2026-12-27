using Orchestra.Component.HttpFoundation;
using Orchestra.Component.Security.Exception;
using Orchestra.Contracts.Security;

namespace Orchestra.Component.Security.Authentication;

public sealed class FormLoginAuthenticator(
    IUserProvider userProvider,
    IPasswordHasherFactory hasherFactory,
    string checkPath = "/login",
    string usernameParameter = "_username",
    string passwordParameter = "_password",
    ICsrfTokenManager? csrfTokenManager = null,
    string csrfTokenId = "authenticate",
    string csrfParameter = "_csrf_token",
    IPasswordUpgrader? passwordUpgrader = null) : IAuthenticator
{
    public bool Supports(Request request)
        => request.IsMethod(HttpMethods.Post)
           && string.Equals(request.PathInfo, checkPath, StringComparison.OrdinalIgnoreCase)
           && (request.Post.Has(usernameParameter) ||
               request.GetContentType().Contains("application/x-www-form-urlencoded", StringComparison.OrdinalIgnoreCase) ||
               request.GetContentType().Contains("multipart/form-data", StringComparison.OrdinalIgnoreCase));

    public async Task<IUser> AuthenticateAsync(Request request, CancellationToken cancellationToken = default)
    {
        if (csrfTokenManager is not null)
        {
            var submittedToken = request.Post.Get<string>(csrfParameter)
                                 ?? request.Headers.Get<string>("X-CSRF-Token")
                                 ?? string.Empty;

            if (!csrfTokenManager.IsTokenValid(new CsrfToken(csrfTokenId, submittedToken)))
                throw new InvalidCsrfTokenException("Invalid CSRF token on login form.");
        }

        var username = request.Post.Get<string>(usernameParameter);
        var password = request.Post.Get<string>(passwordParameter);

        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrEmpty(password))
            throw new AuthenticationException("Missing username or password.");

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
}
