namespace Orchestra.Component.Messenger.Exception;

public sealed class UnrecoverableMessageHandlingException : MessengerException, IUnrecoverableException
{
    public UnrecoverableMessageHandlingException(string message)
        : base(message)
    {
    }

    public UnrecoverableMessageHandlingException(string message, System.Exception innerException)
        : base(message, innerException)
    {
    }
}