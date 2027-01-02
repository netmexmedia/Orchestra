namespace Orchestra.Contracts.Serializer;

public interface IDenormalizer
{
    object? Denormalize(object? data, Type type, string? format = null, SerializationContext? context = null);

    bool SupportsDenormalization(object? data, Type type, string? format = null, SerializationContext? context = null);

    IReadOnlyDictionary<Type, bool> GetSupportedTypes(string? format);
}