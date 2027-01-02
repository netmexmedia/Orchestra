using Orchestra.Component.HttpFoundation;
using Orchestra.Component.Security.Authentication;
using Orchestra.Contracts.Security.Exception;

namespace Orchestra.Component.Security.Event;

public sealed class LoginFailureEvent(
    AuthenticationException exception,
    IAuthenticator authenticator,
    Request request,
    Response? response = null,
    string firewallName = "main") : Contracts.EventDispatcher.Event
{
    public AuthenticationException Exception { get; } = exception;
    public IAuthenticator Authenticator { get; } = authenticator;
    public Request Request { get; } = request;
    public Response? Response { get; set; } = response;
    public string FirewallName { get; } = firewallName;
}