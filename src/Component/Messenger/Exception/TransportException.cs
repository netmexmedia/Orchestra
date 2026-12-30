namespace Orchestra.Component.Messenger.Exception;

public class TransportException : MessengerException
{
    public TransportException(string message)
        : base(message)
    {
    }

    public TransportException(string message, System.Exception innerException)
        : base(message, innerException)
    {
    }
}