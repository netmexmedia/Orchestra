using System.Reflection;
using Orchestra.Component.HttpFoundation;

namespace Orchestra.Component.HttpKernel.Controller.ArgumentResolver;

public interface IArgumentValueResolver
{
    bool Supports(Request request, ParameterInfo parameter);
    object? Resolve(Request request, ParameterInfo parameter);
}