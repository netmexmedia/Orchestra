namespace Orchestra.Component.HttpFoundation.Session;

public interface ISession
{
    string Id { get; }
    bool IsStarted { get; }
    bool IsModified { get; }

    bool Start();
    void Save();
    bool Migrate(bool destroy = false);

    void Set(string key, object? value);
    T? Get<T>(string key, T? defaultValue = default);
    bool Has(string key);
    void Remove(string key);
    void Clear();
    IReadOnlyCollection<string> Keys { get; }
    IReadOnlyDictionary<string, object?> All();

    void AddFlash(string type, string message);
    IReadOnlyDictionary<string, List<string>> ConsumeFlashes();
}