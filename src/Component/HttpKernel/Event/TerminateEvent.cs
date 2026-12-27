using Orchestra.Component.HttpFoundation;
using Orchestra.Contracts.HttpKernel;

namespace Orchestra.Component.HttpKernel.Event;

public class TerminateEvent(Request request, Response response)
    : KernelEvent(request, HttpRequestType.MainRequest)
{
    public Response Response { get; } = response;
}