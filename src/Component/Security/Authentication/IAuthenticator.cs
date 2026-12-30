using Orchestra.Component.HttpFoundation;
using Orchestra.Component.Security.Authentication.Token;
using Orchestra.Contracts.Security;
using Orchestra.Contracts.Security.Exception;

namespace Orchestra.Component.Security.Authentication;

public interface IAuthenticator
{
    bool Supports(Request request);

    Task<IUser> AuthenticateAsync(Request request, CancellationToken cancellationToken = default);

    IToken CreateToken(IUser user, string firewallName)
        => new PostAuthenticationToken(user, firewallName, user.Roles);

    Task<Response?> OnAuthenticationSuccessAsync(
        Request request,
        IToken token,
        string firewallName,
        CancellationToken cancellationToken = default)
        => Task.FromResult<Response?>(null);

    Task<Response?> OnAuthenticationFailureAsync(
        Request request,
        AuthenticationException exception,
        CancellationToken cancellationToken = default)
        => Task.FromResult<Response?>(null);
}