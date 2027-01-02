namespace Orchestra.Component.Messenger.Exception;

public sealed class MessageDecodingFailedException : TransportException
{
    public MessageDecodingFailedException(string message)
        : base(message)
    {
    }

    public MessageDecodingFailedException(string message, System.Exception innerException)
        : base(message, innerException)
    {
    }
}