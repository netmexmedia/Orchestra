using Orchestra.Component.Console.Exception;
using Orchestra.Contracts.Console;

namespace Orchestra.Component.Console.Loader;

public class FactoryCommandLoader(IDictionary<string, Func<Command>> factories) : ICommandLoader
{
    private readonly Dictionary<string, Func<Command>> _factories = new(factories, StringComparer.OrdinalIgnoreCase);

    public object Get(string name)
    {
        if (!_factories.TryGetValue(name, out var factory))
            throw new CommandNotFoundException(name);

        return factory();
    }

    public bool Has(string name) => _factories.ContainsKey(name);

    public IReadOnlyList<string> GetNames() => [.. _factories.Keys];
}