using Orchestra.Component.HttpFoundation.Exception;

namespace Orchestra.Component.HttpFoundation;

public class InputBag(IDictionary<string, object?>? parameters = null) : ParameterBag(parameters)
{
    public string? GetScalar(string key, string? defaultValue = null)
    {
        var value = Get(key);
        if (value is null)
            return defaultValue;

        if (value is System.Collections.IEnumerable and not string)
            throw new BadRequestHttpFoundationException($"Input value \"{key}\" contains a non-scalar value.");

        return Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) ?? defaultValue;
    }
}