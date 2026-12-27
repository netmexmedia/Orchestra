using System.Reflection;
using Orchestra.Component.HttpFoundation;
using Orchestra.Contracts.HttpKernel;

namespace Orchestra.Component.HttpKernel.Event;

public class ControllerEvent(
    Request request,
    object controllerInstance,
    MethodInfo controllerMethod,
    HttpRequestType requestType = HttpRequestType.MainRequest)
    : KernelEvent(request, requestType)
{
    public object ControllerInstance { get; set; } = controllerInstance;
    public MethodInfo ControllerMethod { get; set; } = controllerMethod;
}