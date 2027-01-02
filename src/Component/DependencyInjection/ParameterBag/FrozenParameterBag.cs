namespace Orchestra.Component.DependencyInjection.ParameterBag;

public sealed class FrozenParameterBag : ParameterBag
{
    public FrozenParameterBag(IEnumerable<KeyValuePair<string, object?>> parameters)
        : base(parameters)
    {
        base.Resolve();
    }

    public override void Set(string name, object? value)
        => throw new InvalidOperationException("Cannot modify a FrozenParameterBag after the container has been compiled.");

    public override void Add(IEnumerable<KeyValuePair<string, object?>> parameters)
        => throw new InvalidOperationException("Cannot modify a FrozenParameterBag after the container has been compiled.");

    public override void Remove(string name)
        => throw new InvalidOperationException("Cannot remove parameters from a FrozenParameterBag after the container has been compiled.");

    public override void Clear()
        => throw new InvalidOperationException("Cannot clear a FrozenParameterBag after the container has been compiled.");

    public override void Resolve()
    {
        // Already resolved upon construction.
    }
}