using System.Reflection;
using Orchestra.Component.DependencyInjection;
using Orchestra.Component.HttpFoundation;

namespace Orchestra.Component.HttpKernel.Controller.ArgumentResolver;

public class ServiceValueResolver(IOrchestraContainer container) : IArgumentValueResolver
{
    public bool Supports(Request request, ParameterInfo parameter)
        => !parameter.ParameterType.IsPrimitive &&
           parameter.ParameterType != typeof(string) &&
           parameter.ParameterType != typeof(CancellationToken) &&
           container.Has(parameter.ParameterType);

    public object? Resolve(Request request, ParameterInfo parameter)
        => container.Get(parameter.ParameterType);
}