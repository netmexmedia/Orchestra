using Orchestra.Component.HttpFoundation;
using Orchestra.Contracts.Security;

namespace Orchestra.Component.Security.Event;

public sealed class LogoutEvent(
    Request request,
    IToken? token,
    Response? response = null) : Contracts.EventDispatcher.Event
{
    public Request Request { get; } = request;
    public IToken? Token { get; } = token;
    public Response? Response { get; set; } = response;
}