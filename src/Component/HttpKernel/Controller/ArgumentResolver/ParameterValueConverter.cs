using System.Globalization;

namespace Orchestra.Component.HttpKernel.Controller.ArgumentResolver;

internal static class ParameterValueConverter
{
    public static object? ConvertValue(object? raw, Type parameterType)
    {
        if (raw is null)
            return null;

        var targetType = Nullable.GetUnderlyingType(parameterType) ?? parameterType;
        if (targetType.IsInstanceOfType(raw))
            return raw;

        var text = Convert.ToString(raw, CultureInfo.InvariantCulture);
        if (text is null)
            return null;

        if (targetType == typeof(string))
            return text;

        if (targetType == typeof(Guid))
            return Guid.Parse(text);

        if (targetType.IsEnum)
            return Enum.Parse(targetType, text, ignoreCase: true);

        if (targetType == typeof(bool))
        {
            if (text is "1") return true;
            if (text is "0") return false;
            return bool.Parse(text);
        }

        if (targetType == typeof(DateTimeOffset))
            return DateTimeOffset.Parse(text, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);

        if (targetType == typeof(DateTime))
            return DateTime.Parse(text, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);

        if (targetType == typeof(DateOnly))
            return DateOnly.Parse(text, CultureInfo.InvariantCulture);

        if (targetType == typeof(TimeOnly))
            return TimeOnly.Parse(text, CultureInfo.InvariantCulture);

        if (targetType == typeof(Uri))
            return new Uri(text, UriKind.RelativeOrAbsolute);

        return Convert.ChangeType(raw, targetType, CultureInfo.InvariantCulture);
    }
}