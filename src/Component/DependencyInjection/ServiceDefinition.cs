namespace Orchestra.Component.DependencyInjection;

public enum ServiceLifetime
{
    Singleton,
    Transient
}

public record ServiceTag(string Name, IReadOnlyDictionary<string, object?> Attributes);

public class ServiceDefinition(
    Type serviceType,
    Type implementationType,
    ServiceLifetime lifetime = ServiceLifetime.Singleton)
{
    public Type ServiceType { get; } = serviceType;
    public Type ImplementationType { get; } = implementationType;
    public ServiceLifetime Lifetime { get; set; } = lifetime;
    public Func<IOrchestraContainer, object>? Factory { get; set; }
    public object? Instance { get; set; }

    private readonly List<ServiceTag> _tags = [];
    public IReadOnlyList<ServiceTag> Tags => _tags;

    public ServiceDefinition AddTag(string name, IDictionary<string, object?>? attributes = null)
    {
        var dict = attributes is not null
            ? new Dictionary<string, object?>(attributes)
            : new Dictionary<string, object?>();

        _tags.Add(new ServiceTag(name, dict));
        return this;
    }

    public bool HasTag(string name) => _tags.Any(t => t.Name == name);
}