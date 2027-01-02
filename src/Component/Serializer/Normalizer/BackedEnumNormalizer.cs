using System.Globalization;
using Orchestra.Contracts.Serializer;
using Orchestra.Contracts.Serializer.Exception;

namespace Orchestra.Component.Serializer.Normalizer;

public sealed class BackedEnumNormalizer : AbstractNormalizer
{
    private readonly bool _serializeAsInteger;

    public BackedEnumNormalizer(bool serializeAsInteger = false, SerializationContext? defaultContext = null)
        : base(defaultContext)
    {
        _serializeAsInteger = serializeAsInteger;
    }

    public override IReadOnlyDictionary<Type, bool> GetSupportedTypes(string? format)
        => new Dictionary<Type, bool> { [typeof(Enum)] = true };

    public override bool SupportsNormalization(object? data, string? format = null, SerializationContext? context = null)
        => data is Enum;

    public override object? Normalize(object? data, string? format = null, SerializationContext? context = null)
    {
        if (data is null)
            return null;

        if (data is not Enum enumVal)
            throw NotNormalizableValueException.CreateForUnexpectedDataType("Expected Enum value.", data, [nameof(Enum)]);

        var effective = MergeContext(context);
        var asInt = effective.ContainsKey(SerializationContext.SerializeEnumsAsIntegersKey)
            ? effective.SerializeEnumsAsIntegers
            : _serializeAsInteger;

        return asInt
            ? Convert.ChangeType(enumVal, Enum.GetUnderlyingType(enumVal.GetType()), CultureInfo.InvariantCulture)
            : enumVal.ToString();
    }

    public override bool SupportsDenormalization(object? data, Type type, string? format = null, SerializationContext? context = null)
        => (Nullable.GetUnderlyingType(type) ?? type).IsEnum;

    public override object? Denormalize(object? data, Type type, string? format = null, SerializationContext? context = null)
    {
        var enumType = Nullable.GetUnderlyingType(type) ?? type;

        if (data is null || (data is string empty && string.IsNullOrWhiteSpace(empty) && Nullable.GetUnderlyingType(type) is not null))
            return Nullable.GetUnderlyingType(type) is not null
                ? null
                : throw new NotNormalizableValueException($"Cannot denormalize null into enum \"{enumType.Name}\".");

        if (data.GetType() == enumType)
            return data;

        if (data is string str)
        {
            if (Enum.TryParse(enumType, str, ignoreCase: true, out var parsed))
                return parsed;

            throw new NotNormalizableValueException(
                $"The data must belong to one of the backed enumeration cases of \"{enumType.Name}\".",
                expectedTypes: [enumType.Name],
                currentType: nameof(String));
        }

        if (data is int or long or short or byte or uint or ulong or ushort or sbyte or double or decimal)
        {
            try
            {
                var underlying = Convert.ChangeType(data, Enum.GetUnderlyingType(enumType), CultureInfo.InvariantCulture)!;
                return Enum.ToObject(enumType, underlying);
            }
            catch (System.Exception ex)
            {
                throw new NotNormalizableValueException($"Invalid numeric enum value for \"{enumType.Name}\".", innerException: ex);
            }
        }

        throw NotNormalizableValueException.CreateForUnexpectedDataType(
            $"Expected string or integer for enum \"{enumType.Name}\".",
            data,
            [nameof(String), nameof(Int32)]);
    }
}
