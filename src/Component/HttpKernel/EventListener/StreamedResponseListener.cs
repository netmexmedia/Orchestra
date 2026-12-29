using Orchestra.Component.EventDispatcher;
using Orchestra.Component.HttpFoundation;
using Orchestra.Component.HttpKernel.Event;

namespace Orchestra.Component.HttpKernel.EventListener;

public class StreamedResponseListener(Stream? outputStream = null) : IEventSubscriber
{
    public IEnumerable<EventSubscription> GetSubscribedEvents()
    {
        yield return EventSubscription.For<ResponseEvent>(OnKernelResponse, priority: -1024);
    }

    private async Task OnKernelResponse(ResponseEvent @event, CancellationToken cancellationToken)
    {
        if (outputStream is not null && @event.Response is StreamedResponse { IsSent: false } streamed)
        {
            await streamed.SendContentAsync(outputStream, cancellationToken);
        }
    }
}