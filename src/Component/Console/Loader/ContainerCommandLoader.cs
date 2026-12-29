using Orchestra.Component.Console.Exception;
using Orchestra.Contracts.Console;

namespace Orchestra.Component.Console.Loader;

public class ContainerCommandLoader(IServiceProvider serviceProvider, IDictionary<string, Type> commandMap) : ICommandLoader
{
    private readonly Dictionary<string, Type> _commandMap = new(commandMap, StringComparer.OrdinalIgnoreCase);

    public object Get(string name)
    {
        if (!_commandMap.TryGetValue(name, out var commandType))
            throw new CommandNotFoundException(name);

        return serviceProvider.GetService(commandType)
               ?? throw new CommandNotFoundException(name);
    }

    public bool Has(string name) => _commandMap.ContainsKey(name);

    public IReadOnlyList<string> GetNames() => [.. _commandMap.Keys];
}