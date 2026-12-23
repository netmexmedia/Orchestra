namespace Orchestra.Contracts.Serializer;

public interface ISerializer
{
    string Serialize(object? data, IReadOnlyCollection<string>? groups = null);
}