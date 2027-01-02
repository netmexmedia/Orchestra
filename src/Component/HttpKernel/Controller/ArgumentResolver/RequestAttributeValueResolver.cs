using System.Reflection;
using Orchestra.Component.HttpFoundation;
using Orchestra.Component.HttpKernel.Exception;

namespace Orchestra.Component.HttpKernel.Controller.ArgumentResolver;

public class RequestAttributeValueResolver : IArgumentValueResolver
{
    public bool Supports(Request request, ParameterInfo parameter)
        => parameter.Name is not null && request.Attributes.Has(parameter.Name);

    public object? Resolve(Request request, ParameterInfo parameter)
    {
        var rawValue = request.Attributes.Get(parameter.Name!);
        if (rawValue is null)
            return null;

        try
        {
            return ParameterValueConverter.ConvertValue(rawValue, parameter.ParameterType);
        }
        catch (System.Exception ex)
        {
            throw new BadRequestHttpException($"Invalid route attribute \"{parameter.Name}\": {ex.Message}", ex);
        }
    }
}