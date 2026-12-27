using Orchestra.Component.HttpFoundation;
using Orchestra.Contracts.HttpKernel;

namespace Orchestra.Component.HttpKernel.Event;

public class RequestEvent(Request request, HttpRequestType requestType = HttpRequestType.MainRequest)
    : KernelEvent(request, requestType)
{
    public Response? Response { get; private set; }
    public bool HasResponse => Response is not null;

    public void SetResponse(Response response)
    {
        Response = response;
        StopPropagation();
    }
}