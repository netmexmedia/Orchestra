namespace Orchestra.Component.DependencyInjection;

public sealed class AutoconfigurationRule(Type targetType)
{
    private readonly List<(string Name, IDictionary<string, object?>? Attributes)> _tags = [];
    private ServiceLifetime? _lifetime;
    private bool? _lazy;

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

    public AutoconfigurationRule SetLazy(bool lazy = true)
    {
        _lazy = lazy;
        return this;
    }

    internal void ApplyTo(ServiceDefinition definition)
    {
        if (!definition.IsAutoconfigured)
            return;

        if (!TargetType.IsAssignableFrom(definition.ImplementationType)
            && !TargetType.IsAssignableFrom(definition.ServiceType))
        {
            return;
        }

        if (_lifetime.HasValue)
        {
            definition.Lifetime = _lifetime.Value;
        }

        if (_lazy.HasValue)
        {
            definition.IsLazy = _lazy.Value;
        }

        foreach (var (name, attributes) in _tags)
        {
            definition.AddTag(name, attributes);
        }
    }
}