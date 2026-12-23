using Orchestra.Component.HttpFoundation;

namespace Orchestra.Component.HttpKernel.Event;

public class ExceptionEvent(Request request, System.Exception throwable) : KernelEvent(request)
{
    public System.Exception Throwable { get; set; } = throwable;
    public Response? Response { get; private set; }
    public bool HasResponse => Response is not null;

    public void SetResponse(Response response)
    {
        Response = response;
        StopPropagation();
    }
}