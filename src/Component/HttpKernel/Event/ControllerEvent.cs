using System.Reflection;
using Orchestra.Component.HttpFoundation;

namespace Orchestra.Component.HttpKernel.Event;

public class ControllerEvent(Request request, object controllerInstance, MethodInfo controllerMethod) : KernelEvent(request)
{
    public object ControllerInstance { get; set; } = controllerInstance;
    public MethodInfo ControllerMethod { get; set; } = controllerMethod;
}