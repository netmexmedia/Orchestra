using Orchestra.Component.HttpFoundation;

namespace Orchestra.Component.HttpKernel.Event;

public class ViewEvent(Request request, object? controllerResult) : KernelEvent(request)
{
    public object? ControllerResult { get; } = controllerResult;
    public Response? Response { get; private set; }
    public bool HasResponse => Response is not null;

    public void SetResponse(Response response)
    {
        Response = response;
        StopPropagation();
    }
}