namespace Orchestra.Contracts.Routing;

public interface IUrlGenerator : IRequestContextAware
{
    string Generate(
        string name,
        IDictionary<string, object?>? parameters = null,
        ReferenceType referenceType = ReferenceType.AbsolutePath);
}