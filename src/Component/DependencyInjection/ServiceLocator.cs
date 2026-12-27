using Orchestra.Component.DependencyInjection.Exception;
using Orchestra.Contracts.Service;

namespace Orchestra.Component.DependencyInjection;

public sealed class ServiceLocator<T>(
    IOrchestraContainer container,
    IReadOnlyDictionary<string, Type> serviceMap) : IServiceLocator<T>
    where T : notnull
{
    private readonly Dictionary<string, Type> _map = new(serviceMap, StringComparer.Ordinal);

    public IReadOnlyCollection<string> ProvidedServices => _map.Keys;

    public bool Has(string id) => _map.ContainsKey(id);

    public T Get(string id)
    {
        if (!_map.TryGetValue(id, out var serviceType))
        {
            throw new ServiceNotFoundException(
                typeof(T),
                $"Service \"{id}\" is not registered in the service locator for \"{typeof(T).FullName}\".");
        }

        return (T)container.Get(serviceType);
    }
}