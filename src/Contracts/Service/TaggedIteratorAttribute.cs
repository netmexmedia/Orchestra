namespace Orchestra.Contracts.Service;

[AttributeUsage(AttributeTargets.Parameter)]
public class TaggedIteratorAttribute(
    string tag,
    string? indexAttribute = null,
    string? defaultIndexMethod = null,
    string? defaultPriorityMethod = null,
    string[]? exclude = null) : Attribute
{
    public string Tag { get; } = tag;
    public string? IndexAttribute { get; } = indexAttribute;
    public string? DefaultIndexMethod { get; } = defaultIndexMethod;
    public string? DefaultPriorityMethod { get; } = defaultPriorityMethod;
    public string[] Exclude { get; } = exclude ?? [];
}