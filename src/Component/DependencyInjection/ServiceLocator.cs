using Orchestra.Component.DependencyInjection.Exception;
using Orchestra.Contracts.Service;

namespace Orchestra.Component.DependencyInjection;

public sealed class ServiceLocator<T>(
    IOrchestraContainer container,
    IReadOnlyDictionary<string, Type> serviceMap,
    IReadOnlySet<string>? nullableKeys = null) : IServiceLocator<T>
    where T : notnull
{
    private readonly Dictionary<string, Type> _map = new(serviceMap, StringComparer.Ordinal);
    private readonly HashSet<string> _nullable = nullableKeys is not null
        ? new HashSet<string>(nullableKeys, StringComparer.Ordinal)
        : [];

    public IReadOnlyCollection<string> ProvidedServices => _map.Keys;

    public bool Has(string id) => _map.ContainsKey(id) && container.Has(_map[id]);

    public T Get(string id)
    {
        if (!_map.TryGetValue(id, out var serviceType))
        {
            throw new ServiceNotFoundException(
                typeof(T),
                $"Service \"{id}\" is not registered in the service locator for \"{typeof(T).FullName}\".");
        }

        if (!container.Has(serviceType) && _nullable.Contains(id))
        {
            return default!;
        }

        if (container is ContainerBuilder rootBuilder)
            return (T)rootBuilder.ResolveIsolated(serviceType);

        return (T)container.Get(serviceType);
    }
}