using System.Globalization;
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
        var maxAge = cacheAttr.MaxAge.ToString(CultureInfo.InvariantCulture);
        @event.Response.Headers.Set(HttpHeaders.CacheControl, $"{visibility}, max-age={maxAge}");

        if (!cacheAttr.ETag || @event.Response is StreamedResponse)
            return;

        var hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(@event.Response.Content));
        var etag = $"\"{Convert.ToHexStringLower(hashBytes)[..16]}\"";
        @event.Response.Headers.Set(HttpKernelHeaders.ETag, etag);

        var ifNoneMatch = @event.Request.Headers.Get<string>(HttpKernelHeaders.IfNoneMatch);
        if (MatchesIfNoneMatch(ifNoneMatch, etag))
        {
            @event.Response.StatusCode = HttpStatusCodes.NotModified;
            @event.Response.Content = string.Empty;
        }
    }

    private static bool MatchesIfNoneMatch(string? ifNoneMatchHeader, string currentEtag)
    {
        if (string.IsNullOrWhiteSpace(ifNoneMatchHeader))
            return false;

        var normalizedCurrent = NormalizeWeak(currentEtag);

        foreach (var candidate in ifNoneMatchHeader.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            if (candidate == "*" || string.Equals(NormalizeWeak(candidate), normalizedCurrent, StringComparison.Ordinal))
                return true;
        }

        return false;
    }

    private static string NormalizeWeak(string etag)
        => etag.StartsWith("W/", StringComparison.OrdinalIgnoreCase) ? etag[2..].Trim() : etag.Trim();
}
