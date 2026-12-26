using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using Orchestra.Component.EventDispatcher;
using Orchestra.Component.HttpFoundation;
using Orchestra.Component.HttpKernel.Attribute;
using Orchestra.Component.HttpKernel.Event;
using Orchestra.Component.Routing.Loader;

namespace Orchestra.Component.HttpKernel.EventListener;

public class CacheListener : IEventSubscriber
{
    public IEnumerable<EventSubscription> GetSubscribedEvents()
    {
        yield return EventSubscription.For<ResponseEvent>(OnKernelResponse, priority: -10);
    }

    private static void OnKernelResponse(ResponseEvent @event)
    {
        if (!@event.Request.IsMethod(HttpMethods.Get) && !@event.Request.IsMethod(HttpMethods.Head))
            return;

        if (!@event.Response.IsSuccessful)
            return;

        var controllerRef = @event.Request.Attributes.Get<ControllerReference>(HttpKernelAttributes.Controller);
        if (controllerRef is null) return;

        var cacheAttr = controllerRef.Method.GetCustomAttribute<CacheAttribute>()
                        ?? controllerRef.ControllerType.GetCustomAttribute<CacheAttribute>();

        if (cacheAttr is null) return;

        var visibility = cacheAttr.IsPublic ? "public" : "private";
        @event.Response.Headers.Set(HttpHeaders.CacheControl, $"{visibility}, max-age={cacheAttr.MaxAge}");

        if (!cacheAttr.ETag) return;

        var hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(@event.Response.Content));
        var etag = $"\"{Convert.ToHexStringLower(hashBytes)[..16]}\"";
        @event.Response.Headers.Set(HttpKernelHeaders.ETag, etag);

        var ifNoneMatch = @event.Request.Headers.Get<string>(HttpKernelHeaders.IfNoneMatch);
        if (string.Equals(ifNoneMatch, etag, StringComparison.Ordinal))
        {
            @event.Response.StatusCode = 304;
            @event.Response.Content = string.Empty;
        }
    }
}