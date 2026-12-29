using Orchestra.Component.HttpFoundation;
using Orchestra.Contracts.HttpKernel;

namespace Orchestra.Component.HttpKernel.Event;

public abstract class KernelEvent(Request request, HttpRequestType requestType = HttpRequestType.MainRequest) : Contracts.EventDispatcher.Event
{
    public Request Request { get; } = request;
    public HttpRequestType RequestType { get; } = requestType;
    public bool IsMainRequest => RequestType == HttpRequestType.MainRequest;
}