using System.Reflection;
using Orchestra.Component.HttpFoundation;

namespace Orchestra.Component.HttpKernel.Controller.ArgumentResolver;

public class CancellationTokenValueResolver : IArgumentValueResolver
{
    public bool Supports(Request request, ParameterInfo parameter)
        => parameter.ParameterType == typeof(CancellationToken);

    public object? Resolve(Request request, ParameterInfo parameter)
        => CancellationToken.None;
}