using System.Reflection;
using Orchestra.Component.HttpFoundation;
using Orchestra.Component.HttpKernel.Attribute;
using Orchestra.Component.HttpKernel.Exception;

namespace Orchestra.Component.HttpKernel.Controller.ArgumentResolver;

public class QueryParameterValueResolver : IArgumentValueResolver
{
    public bool Supports(Request request, ParameterInfo parameter)
        => parameter.GetCustomAttribute<MapQueryParameterAttribute>() is not null;

    public object? Resolve(Request request, ParameterInfo parameter)
    {
        var attr = parameter.GetCustomAttribute<MapQueryParameterAttribute>()!;
        var key = attr.Name ?? parameter.Name ?? string.Empty;

        if (!request.Query.Has(key))
        {
            if (parameter.HasDefaultValue)
                return parameter.DefaultValue;

            if (ParameterNullabilityHelper.AllowsNull(parameter))
                return null;

            throw new BadRequestHttpException($"Missing required query parameter \"{key}\".");
        }

        var raw = request.Query.Get(key);
        if (raw is null)
        {
            if (parameter.HasDefaultValue)
                return parameter.DefaultValue;

            if (ParameterNullabilityHelper.AllowsNull(parameter))
                return null;

            throw new BadRequestHttpException($"Missing required query parameter \"{key}\".");
        }

        try
        {
            return ParameterValueConverter.ConvertValue(raw, parameter.ParameterType);
        }
        catch (System.Exception ex)
        {
            throw new BadRequestHttpException($"Invalid value for query parameter \"{key}\": {ex.Message}", ex);
        }
    }
}