using Orchestra.Component.HttpFoundation;

namespace Orchestra.Component.HttpKernel.Event;

public class ResponseEvent(Request request, Response response) : KernelEvent(request)
{
    public Response Response { get; set; } = response;
}