using Orchestra.Contracts.Serializer;

namespace Orchestra.Component.Serializer.Normalizer;

public abstract class AbstractNormalizer(SerializationContext? defaultContext = null)
    : INormalizer, IDenormalizer, INormalizerAware, IDenormalizerAware, ISerializerAware
{
    protected SerializationContext DefaultContext { get; } = defaultContext ?? new SerializationContext();
    protected INormalizer? Normalizer { get; private set; }
    protected IDenormalizer? Denormalizer { get; private set; }
    protected ISerializer? Serializer { get; private set; }

    public void SetNormalizer(INormalizer normalizer) => Normalizer = normalizer;
    public void SetDenormalizer(IDenormalizer denormalizer) => Denormalizer = denormalizer;
    public void SetSerializer(ISerializer serializer) => Serializer = serializer;

    protected SerializationContext MergeContext(SerializationContext? context) =>
        DefaultContext.Merge(context);

    public abstract object? Normalize(object? data, string? format = null, SerializationContext? context = null);

    public abstract bool SupportsNormalization(object? data, string? format = null, SerializationContext? context = null);

    public abstract object? Denormalize(object? data, Type type, string? format = null, SerializationContext? context = null);

    public abstract bool SupportsDenormalization(object? data, Type type, string? format = null, SerializationContext? context = null);

    public abstract IReadOnlyDictionary<Type, bool> GetSupportedTypes(string? format);
}