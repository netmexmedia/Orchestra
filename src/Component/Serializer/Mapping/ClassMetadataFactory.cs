using System.Collections.Concurrent;
using Orchestra.Component.Serializer.Mapping.Loader;

namespace Orchestra.Component.Serializer.Mapping;

public sealed class ClassMetadataFactory(IMappingLoader? loader = null) : IClassMetadataFactory
{
    private readonly IMappingLoader _loader = loader ?? new AttributeLoader();
    private readonly ConcurrentDictionary<Type, ClassMetadata> _cache = new();

    public bool HasMetadataFor(Type type) => type is not null;

    public ClassMetadata GetMetadataFor(Type type)
    {
        ArgumentNullException.ThrowIfNull(type);
        return _cache.GetOrAdd(type, _loader.LoadClassMetadata);
    }
}