using System.Collections.Concurrent;

namespace Orchestra.Component.Validator.Mapping;

public sealed class LazyLoadingMetadataFactory : IMetadataFactory
{
    private readonly ConcurrentDictionary<Type, ClassMetadata> _cache = new();

    public ClassMetadata GetMetadataFor(Type type)
    {
        ArgumentNullException.ThrowIfNull(type);
        return _cache.GetOrAdd(type, static t => new ClassMetadata(t));
    }

    public bool HasMetadataFor(Type type)
    {
        ArgumentNullException.ThrowIfNull(type);
        return true;
    }
}