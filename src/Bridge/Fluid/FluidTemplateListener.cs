using System.Reflection;
using Orchestra.Component.EventDispatcher;
using Orchestra.Component.HttpFoundation;
using Orchestra.Component.HttpKernel.Event;
using Orchestra.Component.Routing.Loader;

namespace Orchestra.Bridge.Fluid;

public class FluidTemplateListener(FluidRenderer renderer, bool debug = true) : IEventSubscriber
{
    public IEnumerable<EventSubscription> GetSubscribedEvents()
    {
        yield return EventSubscription.For<ViewEvent>(OnKernelViewAsync, priority: 10);
    }

    private async Task OnKernelViewAsync(ViewEvent @event, CancellationToken cancellationToken)
    {
        var controllerRef = @event.Request.Attributes.Get<ControllerReference>("_controller");
        var templateAttr = controllerRef?.Method.GetCustomAttribute<TemplateAttribute>();

        if (templateAttr is null)
            return; // Let JsonViewListener handle non-template endpoints!

        if (debug)
            renderer.ClearCache(); // Hot-reload templates during development

        var html = await renderer.RenderAsync(templateAttr.TemplatePath, @event.ControllerResult);
        var headers = new Dictionary<string, object?>
        {
            ["Content-Type"] = "text/html; charset=utf-8"
        };

        @event.SetResponse(new Response(html, templateAttr.StatusCode, headers));
    }
}