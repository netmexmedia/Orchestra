namespace Orchestra.Component.DependencyInjection;

public class ServiceDefinition(
    Type serviceType,
    Type implementationType,
    ServiceLifetime lifetime = ServiceLifetime.Singleton)
{
    private readonly List<ServiceTag> _tags = [];
    private readonly List<object?> _arguments = [];
    private readonly Dictionary<int, object?> _indexedArguments = new();

    internal Lock SyncRoot { get; } = new();

    public Type ServiceType { get; } = serviceType;
    public Type ImplementationType { get; } = implementationType;
    public ServiceLifetime Lifetime { get; set; } = lifetime;
    public Func<IOrchestraContainer, object>? Factory { get; set; }
    public object? Instance { get; set; }
    public bool IsLazy { get; set; }
    public bool IsAutoconfigured { get; set; } = true;
    public string? Name { get; set; }

    public IReadOnlyList<ServiceTag> Tags => _tags;
    public IReadOnlyList<object?> Arguments => _arguments;
    public IReadOnlyDictionary<int, object?> IndexedArguments => _indexedArguments;

    public ServiceDefinition AddTag(string name, IDictionary<string, object?>? attributes = null)
    {
        var dict = attributes is not null
            ? new Dictionary<string, object?>(attributes, StringComparer.Ordinal)
            : new Dictionary<string, object?>(StringComparer.Ordinal);

        _tags.Add(new ServiceTag(name, dict));
        return this;
    }

    public bool HasTag(string name) => _tags.Any(t => string.Equals(t.Name, name, StringComparison.Ordinal));

    public ServiceDefinition SetArguments(params object?[] arguments)
    {
        _arguments.Clear();
        _arguments.AddRange(arguments);
        return this;
    }

    public ServiceDefinition AddArgument(object? argument)
    {
        _arguments.Add(argument);
        return this;
    }

    public ServiceDefinition SetArgument(int index, object? argument)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        _indexedArguments[index] = argument;
        return this;
    }
}
