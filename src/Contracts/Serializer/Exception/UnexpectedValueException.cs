namespace Orchestra.Contracts.Serializer.Exception;

public class UnexpectedValueException : SerializationException
{
    public UnexpectedValueException(string message)
        : base(message)
    {
    }

    public UnexpectedValueException(string message, System.Exception innerException)
        : base(message, innerException)
    {
    }
}