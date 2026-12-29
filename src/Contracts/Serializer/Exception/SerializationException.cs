namespace Orchestra.Contracts.Serializer.Exception;

public class SerializationException : InvalidOperationException, ISerializerException
{
    public SerializationException(string message)
        : base(message)
    {
    }

    public SerializationException(string message, System.Exception innerException)
        : base(message, innerException)
    {
    }
}