using Orchestra.Component.HttpFoundation;
using Orchestra.Component.Security.Authentication;
using Orchestra.Contracts.Security;
using Orchestra.Contracts.Security.Exception;

namespace Orchestra.Tests.Fixtures;

public class TestTokenAuthenticator : IAuthenticator
{
    public bool Supports(Request request) => request.Headers.Has("X-Auth-Token");

    public Task<IUser> AuthenticateAsync(Request request, CancellationToken cancellationToken = default)
    {
        IUser user = request.Headers.Get<string>("X-Auth-Token") switch
        {
            "admin-token" => new TestUser("admin@test.dev", ["ROLE_USER", "ROLE_ADMIN"]),
            "user-token" => new TestUser("user@test.dev", ["ROLE_USER"]),
            _ => throw new AuthenticationException("Bad token")
        };
        return Task.FromResult(user);
    }
}