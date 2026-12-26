using System.Globalization;
using System.Reflection;
using Orchestra.Component.HttpFoundation;

namespace Orchestra.Component.HttpKernel.Controller.ArgumentResolver;

public class RequestAttributeValueResolver : IArgumentValueResolver
{
    public bool Supports(Request request, ParameterInfo parameter)
        => parameter.Name is not null && request.Attributes.Has(parameter.Name);

    public object? Resolve(Request request, ParameterInfo parameter)
    {
        var rawValue = request.Attributes.Get(parameter.Name!);
        if (rawValue is null) return null;

        var targetType = Nullable.GetUnderlyingType(parameter.ParameterType) ?? parameter.ParameterType;
        if (targetType.IsInstanceOfType(rawValue))
            return rawValue;

        return Convert.ChangeType(rawValue, targetType, CultureInfo.InvariantCulture);
    }
}