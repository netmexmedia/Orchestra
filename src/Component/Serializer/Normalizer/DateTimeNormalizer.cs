using System.Globalization;
using Orchestra.Contracts.Serializer;
using Orchestra.Contracts.Serializer.Exception;

namespace Orchestra.Component.Serializer.Normalizer;

public sealed class DateTimeNormalizer : AbstractNormalizer
{
    private readonly string _defaultDateTimeFormat;

    public DateTimeNormalizer(string defaultDateTimeFormat = "O")
    {
        _defaultDateTimeFormat = defaultDateTimeFormat;
    }

    public override IReadOnlyDictionary<Type, bool> GetSupportedTypes(string? format) => new Dictionary<Type, bool>
    {
        [typeof(DateTime)] = true,
        [typeof(DateTimeOffset)] = true,
        [typeof(DateOnly)] = true,
        [typeof(TimeOnly)] = true
    };

    public override bool SupportsNormalization(object? data, string? format = null, SerializationContext? context = null)
        => data is DateTime or DateTimeOffset or DateOnly or TimeOnly;

    public override object? Normalize(object? data, string? format = null, SerializationContext? context = null)
    {
        if (data is null)
            return null;

        var dateFormat = context?.DateTimeFormat ?? _defaultDateTimeFormat;

        return data switch
        {
            DateTime dt => dt.ToString(dateFormat, CultureInfo.InvariantCulture),
            DateTimeOffset dto => dto.ToString(dateFormat, CultureInfo.InvariantCulture),
            DateOnly d => d.ToString(context?.DateTimeFormat ?? "yyyy-MM-dd", CultureInfo.InvariantCulture),
            TimeOnly t => t.ToString(context?.DateTimeFormat ?? "HH:mm:ss.FFFFFFF", CultureInfo.InvariantCulture),
            _ => throw NotNormalizableValueException.CreateForUnexpectedDataType(
                $"Expected DateTime, DateTimeOffset, DateOnly, or TimeOnly, got \"{data.GetType().Name}\".",
                data,
                [nameof(DateTime), nameof(DateTimeOffset), nameof(DateOnly), nameof(TimeOnly)])
        };
    }

    public override bool SupportsDenormalization(object? data, Type type, string? format = null, SerializationContext? context = null)
    {
        var target = Nullable.GetUnderlyingType(type) ?? type;
        return target == typeof(DateTime) ||
               target == typeof(DateTimeOffset) ||
               target == typeof(DateOnly) ||
               target == typeof(TimeOnly);
    }

    public override object? Denormalize(object? data, Type type, string? format = null, SerializationContext? context = null)
    {
        if (data is null)
            return Nullable.GetUnderlyingType(type) is not null ? null : throw new NotNormalizableValueException($"Cannot denormalize null into non-nullable \"{type.Name}\".");

        var target = Nullable.GetUnderlyingType(type) ?? type;

        if (data.GetType() == target)
            return data;

        if (data is not string str || string.IsNullOrWhiteSpace(str))
        {
            throw NotNormalizableValueException.CreateForUnexpectedDataType(
                $"Expected a non-empty date/time string for \"{target.Name}\".",
                data,
                [nameof(String)]);
        }

        var explicitFormat = context?.DateTimeFormat;

        try
        {
            if (target == typeof(DateTime))
            {
                return explicitFormat is not null
                    ? DateTime.ParseExact(str, explicitFormat, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind)
                    : DateTime.Parse(str, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
            }

            if (target == typeof(DateTimeOffset))
            {
                return explicitFormat is not null
                    ? DateTimeOffset.ParseExact(str, explicitFormat, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind)
                    : DateTimeOffset.Parse(str, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
            }

            if (target == typeof(DateOnly))
            {
                return explicitFormat is not null
                    ? DateOnly.ParseExact(str, explicitFormat, CultureInfo.InvariantCulture)
                    : DateOnly.Parse(str, CultureInfo.InvariantCulture);
            }

            if (target == typeof(TimeOnly))
            {
                return explicitFormat is not null
                    ? TimeOnly.ParseExact(str, explicitFormat, CultureInfo.InvariantCulture)
                    : TimeOnly.Parse(str, CultureInfo.InvariantCulture);
            }
        }
        catch (FormatException ex)
        {
            throw new NotNormalizableValueException(
                $"Invalid date/time format \"{str}\" for \"{target.Name}\": {ex.Message}",
                expectedTypes: [target.Name],
                currentType: nameof(String),
                innerException: ex);
        }

        throw new NotNormalizableValueException($"Unsupported target type \"{type.FullName}\".");
    }
}
