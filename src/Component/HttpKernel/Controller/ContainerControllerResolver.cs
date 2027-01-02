using System.Reflection;
using Orchestra.Component.DependencyInjection;
using Orchestra.Component.HttpFoundation;
using Orchestra.Component.Routing.Loader;

namespace Orchestra.Component.HttpKernel.Controller;

public class ContainerControllerResolver(IOrchestraContainer container) : IControllerResolver
{
    public (object Instance, MethodInfo Method)? GetController(Request request)
    {
        var controllerRef = request.Attributes.Get<ControllerReference>(HttpKernelAttributes.Controller);
        if (controllerRef is null)
            return null;

        var instance = container.Get(controllerRef.ControllerType);
        return (instance, controllerRef.Method);
    }
}