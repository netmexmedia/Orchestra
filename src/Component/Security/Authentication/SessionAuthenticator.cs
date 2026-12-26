using Orchestra.Component.HttpFoundation;
using Orchestra.Contracts.Security;

namespace Orchestra.Component.Security.Authentication;

public class SessionAuthenticator : IAuthenticator
{
    public const string SessionUserKey = SecurityKeys.SessionUser;

    public bool Supports(Request request)
        => request.Session?.Has(SessionUserKey) == true;

    public Task<IUser> AuthenticateAsync(Request request, CancellationToken cancellationToken = default)
    {
        var user = request.Session?.Get<IUser>(SessionUserKey)
                   ?? throw new AuthenticationException("Session user missing.");
        return Task.FromResult(user);
    }
}