using Orchestra.Component.EventDispatcher;
using Orchestra.Component.HttpKernel.Event;
using Orchestra.Component.HttpKernel.Exception;
using Orchestra.Component.Routing.Exception;
using Orchestra.Component.Routing.Matcher;

namespace Orchestra.Component.HttpKernel.EventListener;

public class RouterListener(UrlMatcher matcher) : IEventSubscriber
{
    public IEnumerable<EventSubscription> GetSubscribedEvents()
    {
        yield return EventSubscription.For<RequestEvent>(OnKernelRequest, priority: 32);
    }

    private void OnKernelRequest(RequestEvent @event)
    {
        if (@event.Request.Attributes.Has(HttpKernelAttributes.Controller))
            return;

        try
        {
            var parameters = matcher.Match(@event.Request.PathInfo, @event.Request.Method);
            foreach (var (key, value) in parameters)
            {
                @event.Request.Attributes.Set(key, value);
            }
        }
        catch (ResourceNotFoundException ex)
        {
            throw new NotFoundHttpException($"No route found for \"{@event.Request.Method} {@event.Request.PathInfo}\".", ex);
        }
        catch (MethodNotAllowedException ex)
        {
            throw new MethodNotAllowedHttpException(
                ex.AllowedMethods,
                $"No route found for \"{@event.Request.Method} {@event.Request.PathInfo}\": Method Not Allowed (Allow: {string.Join(", ", ex.AllowedMethods)}).",
                ex);
        }
    }
}