namespace Orchestra.Contracts.Serializer;

public interface ISerializer
{
    string Serialize(object? data, IReadOnlyCollection<string>? groups = null);

    string Serialize(object? data, string format, IDictionary<string, object?>? context = null);

    T? Deserialize<T>(string data, string format, IDictionary<string, object?>? context = null);

    object? Deserialize(string data, Type type, string format, IDictionary<string, object?>? context = null);
}