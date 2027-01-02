using Orchestra.Contracts.Serializer.Attribute;

namespace Orchestra.Component.Serializer.Mapping;

public sealed class ClassMetadata
{
    public ClassMetadata(
        Type type,
        IReadOnlyDictionary<string, AttributeMetadata> attributesMetadata,
        DiscriminatorMapAttribute? discriminatorMap = null,
        IReadOnlyList<ContextAttribute>? classContextAttributes = null)
    {
        Type = type;
        AttributesMetadata = attributesMetadata;
        DiscriminatorMap = discriminatorMap;
        ClassContextAttributes = classContextAttributes ?? [];

        var reverse = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var kvp in attributesMetadata)
        {
            if (!string.IsNullOrEmpty(kvp.Value.SerializedName))
                reverse[kvp.Value.SerializedName] = kvp.Key;

            reverse.TryAdd(kvp.Key, kvp.Key);
        }
        SerializedNameToMember = reverse;
    }

    public Type Type { get; }
    public IReadOnlyDictionary<string, AttributeMetadata> AttributesMetadata { get; }
    public IReadOnlyDictionary<string, string> SerializedNameToMember { get; }
    public DiscriminatorMapAttribute? DiscriminatorMap { get; }
    public IReadOnlyList<ContextAttribute> ClassContextAttributes { get; }
}