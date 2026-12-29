namespace Orchestra.Contracts.Serializer.Exception;

public class ExtraAttributesException : SerializationException
{
    public ExtraAttributesException(IReadOnlyList<string> extraAttributes)
        : base($"Extra attributes are not allowed ({string.Join(", ", extraAttributes.Select(a => $"\"{a}\""))}).")
    {
        ExtraAttributes = extraAttributes;
    }

    public IReadOnlyList<string> ExtraAttributes { get; }
}