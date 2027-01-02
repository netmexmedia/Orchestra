namespace Orchestra.Component.Messenger.Exception;

public class MessengerException : System.Exception, IMessengerException
{
    public MessengerException(string message)
        : base(message)
    {
    }

    public MessengerException(string message, System.Exception innerException)
        : base(message, innerException)
    {
    }
}