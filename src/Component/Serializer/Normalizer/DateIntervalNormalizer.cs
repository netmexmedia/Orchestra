using System.Globalization;
using System.Xml;
using Orchestra.Contracts.Serializer;
using Orchestra.Contracts.Serializer.Exception;

namespace Orchestra.Component.Serializer.Normalizer;

public sealed class DateIntervalNormalizer : AbstractNormalizer
{
    public override IReadOnlyDictionary<Type, bool> GetSupportedTypes(string? format)
        => new Dictionary<Type, bool> { [typeof(TimeSpan)] = true };

    public override bool SupportsNormalization(object? data, string? format = null, SerializationContext? context = null)
        => data is TimeSpan;

    public override object? Normalize(object? data, string? format = null, SerializationContext? context = null)
    {
        if (data is null)
            return null;

        if (data is not TimeSpan ts)
            throw NotNormalizableValueException.CreateForUnexpectedDataType("Expected TimeSpan.", data, [nameof(TimeSpan)]);

        return XmlConvert.ToString(ts);
    }

    public override bool SupportsDenormalization(object? data, Type type, string? format = null, SerializationContext? context = null)
        => (Nullable.GetUnderlyingType(type) ?? type) == typeof(TimeSpan);

    public override object? Denormalize(object? data, Type type, string? format = null, SerializationContext? context = null)
    {
        if (data is null)
            return Nullable.GetUnderlyingType(type) is not null ? null : throw new NotNormalizableValueException("Cannot denormalize null into TimeSpan.");

        if (data is TimeSpan ts)
            return ts;

        if (data is not string str || string.IsNullOrWhiteSpace(str))
            throw NotNormalizableValueException.CreateForUnexpectedDataType("Expected TimeSpan string.", data, [nameof(String)]);

        try
        {
            return str.StartsWith('P') || str.StartsWith("-P", StringComparison.Ordinal)
                ? XmlConvert.ToTimeSpan(str)
                : TimeSpan.Parse(str, CultureInfo.InvariantCulture);
        }
        catch (FormatException ex)
        {
            throw new NotNormalizableValueException($"Invalid TimeSpan value \"{str}\".", innerException: ex);
        }
    }
}
