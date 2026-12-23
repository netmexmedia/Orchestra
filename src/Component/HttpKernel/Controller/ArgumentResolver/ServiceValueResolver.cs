using System.Reflection;
using Orchestra.Component.DependencyInjection;
using Orchestra.Component.HttpFoundation;

namespace Orchestra.Component.HttpKernel.Controller.ArgumentResolver;

public class ServiceValueResolver(IOrchestraContainer container) : IArgumentValueResolver
{
    public bool Supports(Request request, ParameterInfo parameter)
        => container.Has(parameter.ParameterType);

    public object? Resolve(Request request, ParameterInfo parameter)
        => container.Get(parameter.ParameterType);
}