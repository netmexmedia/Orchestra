namespace Orchestra.Contracts.Serializer.Attribute;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Interface, AllowMultiple = false, Inherited = true)]
public sealed class DiscriminatorMapAttribute : System.Attribute
{
    public string TypeProperty { get; }
    public IReadOnlyDictionary<string, Type> Mapping { get; }

    public DiscriminatorMapAttribute(string typeProperty, string[] discriminatorValues, Type[] mappedTypes)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(typeProperty);
        ArgumentNullException.ThrowIfNull(discriminatorValues);
        ArgumentNullException.ThrowIfNull(mappedTypes);

        if (discriminatorValues.Length != mappedTypes.Length)
            throw new ArgumentException("Discriminator values and mapped types must have the same length.");

        TypeProperty = typeProperty;

        var dict = new Dictionary<string, Type>(StringComparer.Ordinal);
        for (int i = 0; i < discriminatorValues.Length; i++)
        {
            dict[discriminatorValues[i]] = mappedTypes[i];
        }
        Mapping = dict;
    }
}