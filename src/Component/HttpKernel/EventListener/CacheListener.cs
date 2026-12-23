using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using Orchestra.Component.EventDispatcher;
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

    private void OnKernelResponse(ResponseEvent @event)
    {
        if (!@event.Request.IsMethod("GET") && !@event.Request.IsMethod("HEAD"))
            return;

        if (@event.Response.StatusCode is < 200 or >= 300)
            return;

        var controllerRef = @event.Request.Attributes.Get<ControllerReference>("_controller");
        if (controllerRef is null) return;

        var cacheAttr = controllerRef.Method.GetCustomAttribute<CacheAttribute>()
                        ?? controllerRef.ControllerType.GetCustomAttribute<CacheAttribute>();

        if (cacheAttr is null) return;

        var visibility = cacheAttr.IsPublic ? "public" : "private";
        @event.Response.Headers.Set("Cache-Control", $"{visibility}, max-age={cacheAttr.MaxAge}");

        if (!cacheAttr.ETag) return;

        var hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(@event.Response.Content));
        var etag = $"\"{Convert.ToHexStringLower(hashBytes)[..16]}\"";
        @event.Response.Headers.Set("ETag", etag);

        var ifNoneMatch = @event.Request.Headers.Get<string>("If-None-Match");
        if (string.Equals(ifNoneMatch, etag, StringComparison.Ordinal))
        {
            @event.Response.StatusCode = 304;
            @event.Response.Content = string.Empty;
        }
    }
}