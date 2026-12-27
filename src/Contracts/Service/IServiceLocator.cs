namespace Orchestra.Contracts.Service;

public interface IServiceLocator<out T> where T : notnull
{
    IReadOnlyCollection<string> ProvidedServices { get; }
    bool Has(string id);
    T Get(string id);
}