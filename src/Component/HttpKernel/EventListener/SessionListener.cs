using Orchestra.Component.EventDispatcher;
using Orchestra.Component.HttpFoundation;
using Orchestra.Component.HttpFoundation.Session;
using Orchestra.Component.HttpKernel.Event;

namespace Orchestra.Component.HttpKernel.EventListener;

public class SessionListener(SessionStorage storage) : IEventSubscriber
{
    public const string CookieName = "ORCHESTRA_SESSID";

    public IEnumerable<EventSubscription> GetSubscribedEvents()
    {
        yield return EventSubscription.For<RequestEvent>(OnKernelRequest, priority: 128);
        yield return EventSubscription.For<ResponseEvent>(OnKernelResponse, priority: -128);
    }

    private void OnKernelRequest(RequestEvent @event)
    {
        var sessionId = @event.Request.Cookies.Get<string>(CookieName);
        @event.Request.Session = storage.GetOrCreate(sessionId);
    }

    private void OnKernelResponse(ResponseEvent @event)
    {
        var session = @event.Request.Session;
        if (session is null) return;

        var incomingId = @event.Request.Cookies.Get<string>(CookieName);
        if (session.IsModified || incomingId != session.Id)
        {
            @event.Response.Headers.Set(HttpHeaders.SetCookie, $"{CookieName}={session.Id}; Path=/; HttpOnly; SameSite=Lax");
        }
    }
}