using System.Reflection;
using Orchestra.Component.EventDispatcher;
using Orchestra.Component.HttpFoundation;
using Orchestra.Component.HttpKernel.Attribute;
using Orchestra.Component.HttpKernel.Event;
using Orchestra.Component.Routing.Loader;
using Orchestra.Contracts.Serializer;

namespace Orchestra.Component.HttpKernel.EventListener;

public class JsonViewListener(ISerializer? serializer = null) : IEventSubscriber
{
    public IEnumerable<EventSubscription> GetSubscribedEvents()
    {
        yield return EventSubscription.For<ViewEvent>(OnKernelView, priority: 0);
    }

    private void OnKernelView(ViewEvent @event)
    {
        var controllerRef = @event.Request.Attributes.Get<ControllerReference>(HttpKernelAttributes.Controller);
        var statusAttr = controllerRef?.Method.GetCustomAttribute<StatusCodeAttribute>();
        var groupsAttr = controllerRef?.Method.GetCustomAttribute<SerializerGroupsAttribute>();

        if (@event.ControllerResult is null)
        {
            var status = statusAttr?.StatusCode ?? HttpStatusCodes.NoContent;
            @event.SetResponse(new Response(string.Empty, status));
            return;
        }

        var statusCode = statusAttr?.StatusCode ?? HttpStatusCodes.Ok;

        if (serializer is not null && groupsAttr is not null)
        {
            var json = serializer.Serialize(@event.ControllerResult, groupsAttr.Groups);
            var headers = new Dictionary<string, object?> { [HttpHeaders.ContentType] = MediaTypes.ApplicationJsonUtf8 };
            @event.SetResponse(new Response(json, statusCode, headers));
            return;
        }

        @event.SetResponse(new JsonResponse(@event.ControllerResult, statusCode));
    }
}