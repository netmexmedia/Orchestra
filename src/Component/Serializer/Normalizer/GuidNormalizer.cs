using Orchestra.Contracts.Serializer;
using Orchestra.Contracts.Serializer.Exception;

namespace Orchestra.Component.Serializer.Normalizer;

public sealed class GuidNormalizer : AbstractNormalizer
{
    public override IReadOnlyDictionary<Type, bool> GetSupportedTypes(string? format) =>
        new Dictionary<Type, bool> { [typeof(Guid)] = true };

    public override bool SupportsNormalization(object? data, string? format = null, SerializationContext? context = null) =>
        data is Guid;

    public override bool SupportsDenormalization(object? data, Type type, string? format = null, SerializationContext? context = null) =>
        (Nullable.GetUnderlyingType(type) ?? type) == typeof(Guid);

    public override object? Normalize(object? data, string? format = null, SerializationContext? context = null) =>
        data is Guid g ? g.ToString("D") : null;

    public override object? Denormalize(object? data, Type type, string? format = null, SerializationContext? context = null)
    {
        if (data is null)
            return null;
        if (data is Guid g)
            return g;
        if (data is string s && Guid.TryParse(s, out var parsed))
            return parsed;

        throw NotNormalizableValueException.CreateForUnexpectedDataType(
            $"Invalid Guid value \"{data}\".",
            data,
            [typeof(Guid).FullName!]);
    }
}