namespace Orchestra.Contracts.Serializer.Exception;

public class InvalidArgumentException : ArgumentException, ISerializerException
{
    public InvalidArgumentException(string message)
        : base(message)
    {
    }

    public InvalidArgumentException(string message, System.Exception innerException)
        : base(message, innerException)
    {
    }
}