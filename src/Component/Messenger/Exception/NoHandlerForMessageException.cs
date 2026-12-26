namespace Orchestra.Component.Messenger.Exception;

public sealed class NoHandlerForMessageException : System.Exception, IMessengerException
{
    public Type MessageType { get; }

    public NoHandlerForMessageException(Type messageType)
        : base($"No handler registered for message of type \"{messageType.FullName}\".")
    {
        MessageType = messageType;
    }
}