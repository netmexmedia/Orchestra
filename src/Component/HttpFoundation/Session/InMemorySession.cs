namespace Orchestra.Component.HttpFoundation.Session;

public class InMemorySession(string? id = null) : ISession
{
    private readonly Dictionary<string, object?> _data = new(StringComparer.Ordinal);
    private readonly Dictionary<string, List<string>> _flashes = new(StringComparer.OrdinalIgnoreCase);

    public string Id { get; private set; } = id ?? Guid.NewGuid().ToString("N");
    public bool IsModified { get; private set; }

    public void Set(string key, object? value)
    {
        _data[key] = value;
        IsModified = true;
    }

    public T? Get<T>(string key, T? defaultValue = default)
        => _data.TryGetValue(key, out var val) && val is T typed ? typed : defaultValue;

    public bool Has(string key) => _data.ContainsKey(key);

    public void Remove(string key)
    {
        if (_data.Remove(key))
            IsModified = true;
    }

    public void Clear()
    {
        _data.Clear();
        _flashes.Clear();
        IsModified = true;
    }

    public void AddFlash(string type, string message)
    {
        if (!_flashes.TryGetValue(type, out var list))
        {
            list = [];
            _flashes[type] = list;
        }
        list.Add(message);
        IsModified = true;
    }

    public IReadOnlyDictionary<string, List<string>> ConsumeFlashes()
    {
        if (_flashes.Count == 0)
            return new Dictionary<string, List<string>>();

        var copy = _flashes.ToDictionary(k => k.Key, v => new List<string>(v.Value));
        _flashes.Clear();
        IsModified = true;
        return copy;
    }
}