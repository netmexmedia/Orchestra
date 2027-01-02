using System.Collections.Immutable;
using Orchestra.Component.DependencyInjection.Exception;

namespace Orchestra.Component.DependencyInjection.ParameterBag;

public class ParameterBag : IParameterBag
{
    private readonly Dictionary<string, object?> _parameters;
    private bool _isResolved;

    public ParameterBag(IEnumerable<KeyValuePair<string, object?>>? parameters = null)
    {
        _parameters = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
        if (parameters is not null)
        {
            InitializeParameters(parameters);
        }
    }

    protected void InitializeParameters(IEnumerable<KeyValuePair<string, object?>> parameters)
    {
        foreach (var (key, value) in parameters)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(key);
            _parameters[key] = value;
        }
        _isResolved = false;
    }

    public IReadOnlyDictionary<string, object?> All => _parameters;
    public bool IsResolved => _isResolved;

    public bool Has(string name) => _parameters.ContainsKey(name);

    public object? Get(string name)
    {
        if (!_parameters.TryGetValue(name, out var value))
            throw new ParameterNotFoundException(name);

        if (_isResolved || value is not string str)
            return value;

        return ParameterResolver.ResolvePlaceholdersCore(str, GetRawParameter, ImmutableList.Create(name));
    }

    public T Get<T>(string name)
    {
        var value = Get(name);
        return (T)ParameterValueConverter.ConvertValue(value, typeof(T))!;
    }

    public virtual void Set(string name, object? value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        _parameters[name] = value;
        _isResolved = false;
    }

    public virtual void Add(IEnumerable<KeyValuePair<string, object?>> parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        foreach (var (key, value) in parameters)
        {
            Set(key, value);
        }
    }

    public virtual void Remove(string name)
    {
        _parameters.Remove(name);
    }

    public virtual void Clear()
    {
        _parameters.Clear();
        _isResolved = false;
    }

    public virtual void Resolve()
    {
        if (_isResolved)
            return;

        var resolved = new Dictionary<string, object?>(_parameters.Count, StringComparer.OrdinalIgnoreCase);
        foreach (var (key, value) in _parameters)
        {
            resolved[key] = value is string str
                ? ParameterResolver.ResolvePlaceholdersCore(str, GetRawParameter, ImmutableList.Create(key))
                : value;
        }

        _parameters.Clear();
        foreach (var (key, value) in resolved)
        {
            _parameters[key] = value;
        }

        _isResolved = true;
    }

    private object? GetRawParameter(string name)
    {
        if (!_parameters.TryGetValue(name, out var value))
            throw new ParameterNotFoundException(name);

        return value;
    }
}
