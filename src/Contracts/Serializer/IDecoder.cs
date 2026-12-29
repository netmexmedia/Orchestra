namespace Orchestra.Contracts.Serializer;

public interface IDecoder
{
    object? Decode(string data, string format, SerializationContext? context = null);

    bool SupportsDecoding(string format);
}