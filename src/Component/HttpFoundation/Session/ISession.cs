namespace Orchestra.Component.HttpFoundation.Session;

public interface ISession
{
    string Id { get; }
    bool IsModified { get; }

    void Set(string key, object? value);
    T? Get<T>(string key, T? defaultValue = default);
    bool Has(string key);
    void Remove(string key);
    void Clear();

    void AddFlash(string type, string message);
    IReadOnlyDictionary<string, List<string>> ConsumeFlashes();
}