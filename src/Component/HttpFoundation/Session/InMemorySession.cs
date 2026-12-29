namespace Orchestra.Component.HttpFoundation.Session;

public class InMemorySession(string? id = null) : ISession
{
    private readonly Lock _lock = new();
    private readonly Dictionary<string, object?> _data = new(StringComparer.Ordinal);
    private readonly Dictionary<string, List<string>> _flashes = new(StringComparer.OrdinalIgnoreCase);

    public string Id { get; private set; } = id ?? Guid.NewGuid().ToString("N");
    public bool IsStarted { get; private set; }
    public bool IsModified { get; private set; }

    public IReadOnlyCollection<string> Keys
    {
        get
        {
            lock (_lock)
                return [.. _data.Keys];
        }
    }

    public bool Start()
    {
        lock (_lock)
        {
            IsStarted = true;
            return true;
        }
    }

    public void Save()
    {
        lock (_lock)
        {
            IsModified = false;
        }
    }

    public bool Migrate(bool destroy = false)
    {
        lock (_lock)
        {
            if (destroy)
            {
                _data.Clear();
                _flashes.Clear();
            }

            Id = Guid.NewGuid().ToString("N");
            IsStarted = true;
            IsModified = true;
            return true;
        }
    }

    public void Set(string key, object? value)
    {
        lock (_lock)
        {
            IsStarted = true;
            _data[key] = value;
            IsModified = true;
        }
    }

    public T? Get<T>(string key, T? defaultValue = default)
    {
        lock (_lock)
        {
            return _data.TryGetValue(key, out var val) && val is T typed ? typed : defaultValue;
        }
    }

    public bool Has(string key)
    {
        lock (_lock)
            return _data.ContainsKey(key);
    }

    public void Remove(string key)
    {
        lock (_lock)
        {
            if (_data.Remove(key))
                IsModified = true;
        }
    }

    public void Clear()
    {
        lock (_lock)
        {
            _data.Clear();
            _flashes.Clear();
            IsModified = true;
        }
    }

    public IReadOnlyDictionary<string, object?> All()
    {
        lock (_lock)
            return new Dictionary<string, object?>(_data, StringComparer.Ordinal);
    }

    public void AddFlash(string type, string message)
    {
        lock (_lock)
        {
            IsStarted = true;
            if (!_flashes.TryGetValue(type, out var list))
            {
                list = [];
                _flashes[type] = list;
            }
            list.Add(message);
            IsModified = true;
        }
    }

    public IReadOnlyDictionary<string, List<string>> ConsumeFlashes()
    {
        lock (_lock)
        {
            if (_flashes.Count == 0)
                return new Dictionary<string, List<string>>();

            var copy = _flashes.ToDictionary(k => k.Key, v => new List<string>(v.Value));
            _flashes.Clear();
            IsModified = true;
            return copy;
        }
    }
}
