namespace Orchestra.Contracts.Serializer;

public interface IEncoder
{
    string Encode(object? data, string format, SerializationContext? context = null);

    bool SupportsEncoding(string format);
}