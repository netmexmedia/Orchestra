using Orchestra.Component.HttpFoundation;
using Orchestra.Contracts.Security;
using Orchestra.Contracts.Security.Exception;

namespace Orchestra.Component.Security.Authentication;

public sealed class AccessTokenAuthenticator(
    IAccessTokenHandler tokenHandler,
    IUserProvider userProvider,
    string headerName = HttpHeaders.Authorization,
    string schemePrefix = "Bearer ",
    IUserChecker? userChecker = null) : IAuthenticator
{
    public bool Supports(Request request)
    {
        var raw = request.Headers.Get<string>(headerName);
        if (string.IsNullOrWhiteSpace(raw))
            return false;

        return string.IsNullOrEmpty(schemePrefix) ||
               raw.StartsWith(schemePrefix, StringComparison.OrdinalIgnoreCase);
    }

    public async Task<IUser> AuthenticateAsync(Request request, CancellationToken cancellationToken = default)
    {
        var raw = request.Headers.Get<string>(headerName)
                  ?? throw new AuthenticationException("Missing access token header.");

        var token = !string.IsNullOrEmpty(schemePrefix) && raw.StartsWith(schemePrefix, StringComparison.OrdinalIgnoreCase)
            ? raw[schemePrefix.Length..].Trim()
            : raw.Trim();

        if (string.IsNullOrEmpty(token))
            throw new AuthenticationException("Access token cannot be empty.");

        var userIdentifier = await tokenHandler.GetUserIdentifierFromAsync(token, cancellationToken);
        var user = await userProvider.LoadUserByIdentifierAsync(userIdentifier, cancellationToken)
                   ?? throw new UserNotFoundException($"User \"{userIdentifier}\" not found for access token.")
                   {
                       UserIdentifier = userIdentifier
                   };

        userChecker?.CheckPreAuth(user);
        userChecker?.CheckPostAuth(user);
        return user;
    }
}