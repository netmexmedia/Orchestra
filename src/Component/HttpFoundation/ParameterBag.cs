using System.Globalization;

namespace Orchestra.Component.HttpFoundation;

public class ParameterBag(IDictionary<string, object?>? parameters = null)
{
    private readonly Dictionary<string, object?> _parameters = parameters is not null
        ? new Dictionary<string, object?>(parameters, StringComparer.OrdinalIgnoreCase)
        : new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);

    public IReadOnlyDictionary<string, object?> All() => _parameters;

    public int Count => _parameters.Count;

    public bool Has(string key) => _parameters.ContainsKey(key);

    public object? Get(string key, object? defaultValue = null)
        => _parameters.TryGetValue(key, out var value) ? value : defaultValue;

    public T? Get<T>(string key, T? defaultValue = default)
    {
        if (!_parameters.TryGetValue(key, out var value) || value is null)
            return defaultValue;

        if (value is T typed)
            return typed;

        try
        {
            return (T)Convert.ChangeType(value, typeof(T), CultureInfo.InvariantCulture);
        }
        catch
        {
            return defaultValue;
        }
    }

    public void Set(string key, object? value) => _parameters[key] = value;

    public void Remove(string key) => _parameters.Remove(key);
}