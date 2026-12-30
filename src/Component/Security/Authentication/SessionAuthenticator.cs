using System.Security.Authentication;
using Orchestra.Component.HttpFoundation;
using Orchestra.Contracts.Security;

namespace Orchestra.Component.Security.Authentication;

public class SessionAuthenticator(
    IUserProvider? userProvider = null,
    IUserChecker? userChecker = null) : IAuthenticator
{
    public const string SessionUserKey = SecurityKeys.SessionUser;

    public bool Supports(Request request)
        => request.Session?.Has(SessionUserKey) == true;

    public async Task<IUser> AuthenticateAsync(Request request, CancellationToken cancellationToken = default)
    {
        var user = request.Session?.Get<IUser>(SessionUserKey)
                   ?? throw new AuthenticationException("Session user missing.");

        if (userProvider is not null && userProvider.SupportsClass(user.GetType()))
        {
            user = await userProvider.RefreshUserAsync(user, cancellationToken);
            request.Session?.Set(SessionUserKey, user);
        }

        userChecker?.CheckPostAuth(user);
        return user;
    }
}