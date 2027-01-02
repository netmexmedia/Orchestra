using System.Globalization;

namespace Orchestra.Component.DependencyInjection.ParameterBag;

internal static class ParameterValueConverter
{
    public static object? ConvertValue(object? rawValue, Type targetType)
    {
        if (rawValue is null)
        {
            if (!targetType.IsValueType || Nullable.GetUnderlyingType(targetType) is not null)
                return null;

            throw new InvalidCastException($"Cannot assign null to non-nullable value type \"{targetType.FullName}\".");
        }

        if (targetType.IsInstanceOfType(rawValue))
            return rawValue;

        var underlyingType = Nullable.GetUnderlyingType(targetType) ?? targetType;

        if (underlyingType == typeof(string))
            return Convert.ToString(rawValue, CultureInfo.InvariantCulture);

        if (underlyingType.IsEnum)
        {
            if (rawValue is string enumStr)
                return Enum.Parse(underlyingType, enumStr, ignoreCase: true);

            return Enum.ToObject(underlyingType, rawValue);
        }

        if (underlyingType == typeof(Guid))
            return rawValue is Guid g ? g : Guid.Parse(Convert.ToString(rawValue, CultureInfo.InvariantCulture)!);

        if (underlyingType == typeof(TimeSpan))
            return rawValue is TimeSpan ts ? ts : TimeSpan.Parse(Convert.ToString(rawValue, CultureInfo.InvariantCulture)!, CultureInfo.InvariantCulture);

        if (underlyingType == typeof(DateOnly))
            return rawValue is DateOnly d ? d : DateOnly.Parse(Convert.ToString(rawValue, CultureInfo.InvariantCulture)!, CultureInfo.InvariantCulture);

        if (underlyingType == typeof(TimeOnly))
            return rawValue is TimeOnly t ? t : TimeOnly.Parse(Convert.ToString(rawValue, CultureInfo.InvariantCulture)!, CultureInfo.InvariantCulture);

        if (underlyingType == typeof(DateTime))
            return rawValue is DateTime dt ? dt : DateTime.Parse(Convert.ToString(rawValue, CultureInfo.InvariantCulture)!, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);

        if (underlyingType == typeof(DateTimeOffset))
            return rawValue is DateTimeOffset dto ? dto : DateTimeOffset.Parse(Convert.ToString(rawValue, CultureInfo.InvariantCulture)!, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);

        if (underlyingType == typeof(Uri))
            return rawValue is Uri u ? u : new Uri(Convert.ToString(rawValue, CultureInfo.InvariantCulture)!, UriKind.RelativeOrAbsolute);

        if (underlyingType == typeof(bool) && rawValue is string boolStr)
        {
            if (boolStr is "1" or "yes" or "on" or "true" or "TRUE" or "True")
                return true;
            if (boolStr is "0" or "no" or "off" or "false" or "FALSE" or "False")
                return false;
        }

        return Convert.ChangeType(rawValue, underlyingType, CultureInfo.InvariantCulture);
    }
}
