namespace Orchestra.Contracts.Serializer.Exception;

public class NotEncodableValueException : UnexpectedValueException
{
    public NotEncodableValueException(string message)
        : base(message)
    {
    }

    public NotEncodableValueException(string message, System.Exception innerException)
        : base(message, innerException)
    {
    }
}