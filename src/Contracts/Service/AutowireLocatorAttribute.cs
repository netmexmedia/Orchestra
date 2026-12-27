namespace Orchestra.Contracts.Service;

[AttributeUsage(AttributeTargets.Parameter)]
public class AutowireLocatorAttribute : Attribute
{
    public string? Tag { get; }
    public Type? ServiceType { get; }
    public string? IndexAttribute { get; }
    public string? DefaultIndexMethod { get; }
    public string[] Exclude { get; }

    public AutowireLocatorAttribute(
        string? tag = null,
        string? indexAttribute = null,
        string? defaultIndexMethod = null,
        string[]? exclude = null)
    {
        Tag = tag;
        IndexAttribute = indexAttribute;
        DefaultIndexMethod = defaultIndexMethod;
        Exclude = exclude ?? [];
    }

    public AutowireLocatorAttribute(
        Type serviceType,
        string? defaultIndexMethod = null,
        string[]? exclude = null)
    {
        ServiceType = serviceType;
        DefaultIndexMethod = defaultIndexMethod;
        Exclude = exclude ?? [];
    }
}