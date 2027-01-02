namespace Orchestra.Component.Messenger.Exception;

public sealed class NoHandlerForMessageException : MessengerException
{
    public Type MessageType { get; }

    public NoHandlerForMessageException(Type messageType)
        : base($"No handler registered for message of type \"{messageType.FullName}\".")
    {
        MessageType = messageType;
    }
}