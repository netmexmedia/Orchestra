namespace Orchestra.Contracts.Serializer.Exception;

public class CircularReferenceException : SerializationException
{
    public CircularReferenceException(string message)
        : base(message)
    {
    }
}