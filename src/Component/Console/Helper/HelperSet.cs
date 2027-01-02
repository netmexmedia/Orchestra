using System.Collections;
using Orchestra.Component.Console.Exception;

namespace Orchestra.Component.Console.Helper;

public class HelperSet : IEnumerable<IHelper>
{
    private readonly Dictionary<string, IHelper> _helpers = new(StringComparer.OrdinalIgnoreCase);

    public Command? Command { get; set; }

    public HelperSet(IEnumerable<IHelper>? helpers = null)
    {
        if (helpers is not null)
        {
            foreach (var helper in helpers)
                Set(helper);
        }
    }

    public void Set(IHelper helper, string? alias = null)
    {
        _helpers[helper.Name] = helper;
        if (!string.IsNullOrWhiteSpace(alias))
            _helpers[alias] = helper;

        helper.HelperSet = this;
    }

    public bool Has(string name) => _helpers.ContainsKey(name);

    public IHelper Get(string name)
    {
        if (!_helpers.TryGetValue(name, out var helper))
            throw new InvalidArgumentException($"The helper \"{name}\" is not defined.");

        return helper;
    }

    public T Get<T>(string? name = null) where T : class, IHelper
    {
        if (name is not null)
            return Get(name) as T ?? throw new InvalidArgumentException($"The helper \"{name}\" is not of type {typeof(T).Name}.");

        return _helpers.Values.OfType<T>().FirstOrDefault()
               ?? throw new InvalidArgumentException($"No helper of type {typeof(T).Name} is registered.");
    }

    public IEnumerator<IHelper> GetEnumerator() => _helpers.Values.Distinct().GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}