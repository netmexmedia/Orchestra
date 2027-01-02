using System.Globalization;
using System.Numerics;
using Orchestra.Contracts.Serializer.Exception;

namespace Orchestra.Component.Serializer.Normalizer;

internal static class ScalarTypeConverter
{
    public static bool IsPrimitiveScalar(Type type)
    {
        var nonNull = Nullable.GetUnderlyingType(type) ?? type;
        return nonNull.IsPrimitive ||
               nonNull == typeof(string) ||
               nonNull == typeof(decimal);
    }

    public static object? ConvertToTarget(object rawValue, Type targetType, string? path = null)
    {
        var nonNullType = Nullable.GetUnderlyingType(targetType) ?? targetType;

        if (nonNullType.IsInstanceOfType(rawValue))
            return rawValue;

        try
        {
            if (nonNullType == typeof(string))
                return Convert.ToString(rawValue, CultureInfo.InvariantCulture);

            if (nonNullType == typeof(bool))
            {
                if (rawValue is bool b) return b;
                if (rawValue is string s)
                {
                    if (bool.TryParse(s, out var parsedBool)) return parsedBool;
                    if (s == "1") return true;
                    if (s == "0") return false;
                }
                if (rawValue is IConvertible c)
                    return c.ToBoolean(CultureInfo.InvariantCulture);
            }

            if (nonNullType == typeof(BigInteger))
                return BigInteger.Parse(Convert.ToString(rawValue, CultureInfo.InvariantCulture)!, CultureInfo.InvariantCulture);

            if (nonNullType == typeof(Int128))
                return Int128.Parse(Convert.ToString(rawValue, CultureInfo.InvariantCulture)!, CultureInfo.InvariantCulture);

            if (nonNullType == typeof(UInt128))
                return UInt128.Parse(Convert.ToString(rawValue, CultureInfo.InvariantCulture)!, CultureInfo.InvariantCulture);

            if (nonNullType == typeof(Half))
                return Half.Parse(Convert.ToString(rawValue, CultureInfo.InvariantCulture)!, CultureInfo.InvariantCulture);

            if (IsPrimitiveScalar(nonNullType))
                return Convert.ChangeType(rawValue, nonNullType, CultureInfo.InvariantCulture);
        }
        catch (System.Exception ex) when (ex is not ISerializerException)
        {
            var location = path is not null ? $" at \"{path}\"" : string.Empty;
            throw NotNormalizableValueException.CreateForUnexpectedDataType(
                $"Failed to convert \"{rawValue}\" to \"{nonNullType.FullName}\"{location}: {ex.Message}",
                rawValue,
                [nonNullType.FullName ?? nonNullType.Name],
                path,
                ex);
        }

        throw NotNormalizableValueException.CreateForUnexpectedDataType(
            $"Cannot convert value of type \"{rawValue.GetType().FullName}\" to \"{nonNullType.FullName}\"{(path is not null ? $" at \"{path}\"" : string.Empty)}.",
            rawValue,
            [nonNullType.FullName ?? nonNullType.Name],
            path);
    }
}
