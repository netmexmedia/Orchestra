using Orchestra.Component.HttpFoundation;
using Orchestra.Component.Security.Authentication;
using Orchestra.Contracts.Security;

namespace Orchestra.Component.Security.Event;

public sealed class LoginSuccessEvent(
    IAuthenticator authenticator,
    IToken authenticatedToken,
    Request request,
    Response? response = null,
    string firewallName = "main") : Contracts.EventDispatcher.Event
{
    public IAuthenticator Authenticator { get; } = authenticator;
    public IToken AuthenticatedToken { get; } = authenticatedToken;
    public IUser User => AuthenticatedToken.User!;
    public Request Request { get; } = request;
    public Response? Response { get; set; } = response;
    public string FirewallName { get; } = firewallName;
}