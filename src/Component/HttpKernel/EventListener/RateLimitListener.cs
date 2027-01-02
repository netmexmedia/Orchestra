using System.Collections.Concurrent;
using System.Globalization;
using System.Reflection;
using Orchestra.Component.EventDispatcher;
using Orchestra.Component.HttpKernel.Attribute;
using Orchestra.Component.HttpKernel.Event;
using Orchestra.Component.HttpKernel.Exception;

namespace Orchestra.Component.HttpKernel.EventListener;

public class RateLimitListener(TimeProvider? timeProvider = null) : IEventSubscriber
{
    private sealed record WindowEntry(int Count, DateTimeOffset ResetAt);
    private readonly ConcurrentDictionary<string, WindowEntry> _windows = new();
    private readonly TimeProvider _timeProvider = timeProvider ?? TimeProvider.System;
    private int _requestCounter;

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

        var now = _timeProvider.GetUtcNow();
        if (Interlocked.Increment(ref _requestCounter) % 256 == 0)
        {
            PruneExpired(now);
        }

        var clientKey = @event.Request.Headers.Get<string>(HttpKernelHeaders.ApiToken)
                        ?? @event.Request.Headers.Get<string>(HttpKernelHeaders.ForwardedFor)
                        ?? @event.Request.ClientIp
                        ?? "anonymous";

        var bucketKey = $"{@event.ControllerInstance.GetType().FullName}.{@event.ControllerMethod.Name}:{clientKey}";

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
            var limit = @event.Request.Attributes.Get<int>(HttpKernelAttributes.RateLimitLimit);
            var remaining = @event.Request.Attributes.Get<int>(HttpKernelAttributes.RateLimitRemaining);
            @event.Response.Headers.Set(HttpKernelHeaders.RateLimitLimit, limit.ToString(CultureInfo.InvariantCulture));
            @event.Response.Headers.Set(HttpKernelHeaders.RateLimitRemaining, remaining.ToString(CultureInfo.InvariantCulture));
        }
    }

    private void PruneExpired(DateTimeOffset now)
    {
        foreach (var (key, entry) in _windows)
        {
            if (entry.ResetAt <= now)
            {
                _windows.TryRemove(key, out _);
            }
        }
    }
}
