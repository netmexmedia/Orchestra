using Orchestra.Component.EventDispatcher;
using Orchestra.Component.HttpKernel.Event;

namespace Orchestra.Component.HttpKernel.EventListener;

public class ResponseListener : IEventSubscriber
{
    public IEnumerable<EventSubscription> GetSubscribedEvents()
    {
        yield return EventSubscription.For<ResponseEvent>(OnKernelResponse, priority: 0);
    }

    private static void OnKernelResponse(ResponseEvent @event)
    {
        if (!@event.IsMainRequest)
            return;

        @event.Response.Prepare(@event.Request);
    }
}