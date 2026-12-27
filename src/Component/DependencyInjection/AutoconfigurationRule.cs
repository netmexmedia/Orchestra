namespace Orchestra.Component.DependencyInjection;

public sealed class AutoconfigurationRule(Type targetType)
{
    private readonly List<(string Name, IDictionary<string, object?>? Attributes)> _tags = [];
    private ServiceLifetime? _lifetime;

    public Type TargetType { get; } = targetType;

    public AutoconfigurationRule AddTag(string name, IDictionary<string, object?>? attributes = null)
    {
        _tags.Add((name, attributes));
        return this;
    }

    public AutoconfigurationRule SetLifetime(ServiceLifetime lifetime)
    {
        _lifetime = lifetime;
        return this;
    }

    internal void ApplyTo(ServiceDefinition definition)
    {
        if (!TargetType.IsAssignableFrom(definition.ImplementationType)
            && !TargetType.IsAssignableFrom(definition.ServiceType))
        {
            return;
        }

        if (_lifetime.HasValue)
        {
            definition.Lifetime = _lifetime.Value;
        }

        foreach (var (name, attributes) in _tags)
        {
            definition.AddTag(name, attributes);
        }
    }
}