using Orchestra.Contracts.Serializer;
using Orchestra.Contracts.Serializer.Exception;

namespace Orchestra.Component.Serializer.Normalizer;

public sealed class UriNormalizer : AbstractNormalizer
{
    public override IReadOnlyDictionary<Type, bool> GetSupportedTypes(string? format) =>
        new Dictionary<Type, bool> { [typeof(Uri)] = true };

    public override bool SupportsNormalization(object? data, string? format = null, SerializationContext? context = null) =>
        data is Uri;

    public override bool SupportsDenormalization(object? data, Type type, string? format = null, SerializationContext? context = null) =>
        type == typeof(Uri);

    public override object? Normalize(object? data, string? format = null, SerializationContext? context = null) =>
        data is Uri uri ? uri.OriginalString : null;

    public override object? Denormalize(object? data, Type type, string? format = null, SerializationContext? context = null)
    {
        if (data is null)
            return null;
        if (data is Uri uri)
            return uri;
        if (data is string s && Uri.TryCreate(s, UriKind.RelativeOrAbsolute, out var parsed))
            return parsed;

        throw NotNormalizableValueException.CreateForUnexpectedDataType(
            $"Invalid Uri value \"{data}\".",
            data,
            [typeof(Uri).FullName!]);
    }
}