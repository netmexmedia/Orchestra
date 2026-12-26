namespace Orchestra.Component.Messenger.Exception;

public sealed class InvalidHandlerException : System.Exception, IMessengerException
{
    public InvalidHandlerException(string message)
        : base(message)
    {
    }

    public InvalidHandlerException(string message, System.Exception innerException)
        : base(message, innerException)
    {
    }

    public static InvalidHandlerException MissingHandlerMethod(Type handlerType, string methodName)
        => new($"Handler \"{handlerType.FullName}\" must define a public \"{methodName}\" method.");

    public static InvalidHandlerException UnresolvableMessageType(Type handlerType, string methodName)
        => new($"Cannot determine message type for \"{handlerType.FullName}.{methodName}\".");
}