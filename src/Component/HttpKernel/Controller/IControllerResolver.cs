using System.Reflection;
using Orchestra.Component.HttpFoundation;

namespace Orchestra.Component.HttpKernel.Controller;

public interface IControllerResolver
{
    (object Instance, MethodInfo Method)? GetController(Request request);
}