using Orchestra.Component.HttpFoundation;
using Orchestra.Contracts.HttpKernel;

namespace Orchestra.Component.HttpKernel.Event;

public class ResponseEvent(
    Request request,
    Response response,
    HttpRequestType requestType = HttpRequestType.MainRequest)
    : KernelEvent(request, requestType)
{
    public Response Response { get; set; } = response;
}