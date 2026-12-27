using Orchestra.Component.HttpFoundation;
using Orchestra.Contracts.HttpKernel;

namespace Orchestra.Component.HttpKernel.Event;

public class FinishRequestEvent(Request request, HttpRequestType requestType = HttpRequestType.MainRequest)
    : KernelEvent(request, requestType);