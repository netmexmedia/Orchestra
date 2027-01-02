using Orchestra.Component.Serializer.Mapping;

namespace Orchestra.Component.Serializer.NameConverter;

public sealed class MetadataAwareNameConverter : INameConverter
{
    private readonly IClassMetadataFactory _metadataFactory;
    private readonly INameConverter? _fallback;

    public MetadataAwareNameConverter(IClassMetadataFactory metadataFactory, INameConverter? fallback = null)
    {
        _metadataFactory = metadataFactory ?? throw new ArgumentNullException(nameof(metadataFactory));
        _fallback = fallback;
    }

    public string Normalize(string propertyName)
        => _fallback is not null ? _fallback.Normalize(propertyName) : propertyName;

    public string Denormalize(string propertyName)
        => _fallback is not null ? _fallback.Denormalize(propertyName) : propertyName;

    public string Normalize(string propertyName, Type? ownerType)
    {
        if (ownerType is not null)
        {
            var metadata = _metadataFactory.GetMetadataFor(ownerType);
            if (metadata.AttributesMetadata.TryGetValue(propertyName, out var attrMeta) &&
                !string.IsNullOrEmpty(attrMeta.SerializedName))
            {
                return attrMeta.SerializedName;
            }
        }

        return Normalize(propertyName);
    }

    public string Denormalize(string propertyName, Type? ownerType)
    {
        if (ownerType is not null)
        {
            var metadata = _metadataFactory.GetMetadataFor(ownerType);
            if (metadata.SerializedNameToMember.TryGetValue(propertyName, out var memberName))
                return memberName;
        }

        return Denormalize(propertyName);
    }
}