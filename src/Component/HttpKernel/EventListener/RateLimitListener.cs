using System.Collections.Concurrent;
using System.Reflection;
using Orchestra.Component.EventDispatcher;
using Orchestra.Component.HttpKernel.Attribute;
using Orchestra.Component.HttpKernel.Event;
using Orchestra.Component.HttpKernel.Exception;

namespace Orchestra.Component.HttpKernel.EventListener;

public class RateLimitListener : IEventSubscriber
{
    private sealed record WindowEntry(int Count, DateTimeOffset ResetAt);
    private readonly ConcurrentDictionary<string, WindowEntry> _windows = new();

    public IEnumerable<EventSubscription> GetSubscribedEvents()
    {
        yield return EventSubscription.For<ControllerEvent>(OnKernelController, priority: 10);
        yield return EventSubscription.For<ResponseEvent>(OnKernelResponse, priority: 0);
    }

    private void OnKernelController(ControllerEvent @event)
    {
        var limitAttr = @event.ControllerMethod.GetCustomAttribute<RateLimitAttribute>()
                        ?? @event.ControllerInstance.GetType().GetCustomAttribute<RateLimitAttribute>();

        if (limitAttr is null) return;

        var clientKey = @event.Request.Headers.Get<string>(HttpKernelHeaders.ApiToken)
                        ?? @event.Request.Headers.Get<string>(HttpKernelHeaders.ForwardedFor)
                        ?? @event.Request.ClientIp
                        ?? "anonymous";

        var bucketKey = $"{@event.ControllerInstance.GetType().Name}.{@event.ControllerMethod.Name}:{clientKey}";
        var now = DateTimeOffset.UtcNow;

        var updated = _windows.AddOrUpdate(
            bucketKey,
            _ => new WindowEntry(1, now.AddSeconds(limitAttr.WindowSeconds)),
            (_, existing) => existing.ResetAt <= now
                ? new WindowEntry(1, now.AddSeconds(limitAttr.WindowSeconds))
                : existing with { Count = existing.Count + 1 });

        var remaining = Math.Max(0, limitAttr.Limit - updated.Count);
        var retryAfter = Math.Max(1, (int)Math.Ceiling((updated.ResetAt - now).TotalSeconds));

        @event.Request.Attributes.Set(HttpKernelAttributes.RateLimitLimit, limitAttr.Limit);
        @event.Request.Attributes.Set(HttpKernelAttributes.RateLimitRemaining, remaining);

        if (updated.Count > limitAttr.Limit)
        {
            throw new TooManyRequestsHttpException(retryAfter, $"Rate limit exceeded. Try again in {retryAfter}s.");
        }
    }

    private static void OnKernelResponse(ResponseEvent @event)
    {
        if (@event.Request.Attributes.Has(HttpKernelAttributes.RateLimitLimit))
        {
            @event.Response.Headers.Set(HttpKernelHeaders.RateLimitLimit, @event.Request.Attributes.Get(HttpKernelAttributes.RateLimitLimit));
            @event.Response.Headers.Set(HttpKernelHeaders.RateLimitRemaining, @event.Request.Attributes.Get(HttpKernelAttributes.RateLimitRemaining));
        }
    }
}
