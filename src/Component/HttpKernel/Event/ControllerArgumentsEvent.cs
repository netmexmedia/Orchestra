using System.Reflection;
using Orchestra.Component.HttpFoundation;
using Orchestra.Contracts.HttpKernel;

namespace Orchestra.Component.HttpKernel.Event;

public class ControllerArgumentsEvent(
    Request request,
    object controllerInstance,
    MethodInfo controllerMethod,
    object?[] arguments,
    HttpRequestType requestType = HttpRequestType.MainRequest)
    : KernelEvent(request, requestType)
{
    public object ControllerInstance { get; } = controllerInstance;
    public MethodInfo ControllerMethod { get; } = controllerMethod;
    public object?[] Arguments { get; set; } = arguments;
}