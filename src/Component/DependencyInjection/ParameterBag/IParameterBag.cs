namespace Orchestra.Component.DependencyInjection.ParameterBag;

public interface IParameterBag
{
    IReadOnlyDictionary<string, object?> All { get; }
    bool Has(string name);
    object? Get(string name);
    T Get<T>(string name);
    void Set(string name, object? value);
    void Add(IEnumerable<KeyValuePair<string, object?>> parameters);
    void Remove(string name);
    void Clear();
    void Resolve();
    bool IsResolved { get; }
}