using System.Globalization;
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
            var nullability = new NullabilityInfoContext().Create(parameter);
            if (parameter.HasDefaultValue)
                return parameter.DefaultValue;

            if (nullability.WriteState == NullabilityState.Nullable || Nullable.GetUnderlyingType(parameter.ParameterType) is not null)
                return null;

            throw new BadRequestHttpException($"Missing required query parameter \"{key}\".");
        }

        var raw = request.Query.Get(key);
        if (raw is null)
            return null;

        var targetType = Nullable.GetUnderlyingType(parameter.ParameterType) ?? parameter.ParameterType;
        if (targetType.IsInstanceOfType(raw))
            return raw;

        try
        {
            if (targetType == typeof(Guid) && Guid.TryParse(raw.ToString(), out var guid))
                return guid;

            if (targetType.IsEnum && Enum.TryParse(targetType, raw.ToString(), ignoreCase: true, out var enumVal))
                return enumVal;

            return Convert.ChangeType(raw, targetType, CultureInfo.InvariantCulture);
        }
        catch (System.Exception ex)
        {
            throw new BadRequestHttpException($"Invalid value for query parameter \"{key}\": {ex.Message}", ex);
        }
    }
}
