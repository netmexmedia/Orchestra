namespace Orchestra.Contracts.Serializer;

public interface INormalizer
{
    object? Normalize(object? data, string? format = null, SerializationContext? context = null);

    bool SupportsNormalization(object? data, string? format = null, SerializationContext? context = null);

    IReadOnlyDictionary<Type, bool> GetSupportedTypes(string? format);
}