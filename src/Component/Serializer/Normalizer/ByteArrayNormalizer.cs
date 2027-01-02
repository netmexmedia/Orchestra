using Orchestra.Contracts.Serializer;
using Orchestra.Contracts.Serializer.Exception;

namespace Orchestra.Component.Serializer.Normalizer;

public sealed class ByteArrayNormalizer : AbstractNormalizer
{
    public override IReadOnlyDictionary<Type, bool> GetSupportedTypes(string? format) =>
        new Dictionary<Type, bool> { [typeof(byte[])] = true };

    public override bool SupportsNormalization(object? data, string? format = null, SerializationContext? context = null) =>
        data is byte[];

    public override bool SupportsDenormalization(object? data, Type type, string? format = null, SerializationContext? context = null) =>
        type == typeof(byte[]);

    public override object? Normalize(object? data, string? format = null, SerializationContext? context = null) =>
        data is byte[] bytes ? Convert.ToBase64String(bytes) : null;

    public override object? Denormalize(object? data, Type type, string? format = null, SerializationContext? context = null)
    {
        if (data is null)
            return null;
        if (data is byte[] bytes)
            return bytes;
        if (data is string s)
        {
            try
            {
                return Convert.FromBase64String(s);
            }
            catch (FormatException ex)
            {
                throw NotNormalizableValueException.CreateForUnexpectedDataType(
                    $"Invalid Base64 byte[] value: {ex.Message}",
                    data,
                    [typeof(byte[]).FullName!],
                    innerException: ex);
            }
        }

        throw NotNormalizableValueException.CreateForUnexpectedDataType(
            $"Expected Base64 string for byte[], got \"{data.GetType().FullName}\".",
            data,
            [typeof(byte[]).FullName!]);
    }
}