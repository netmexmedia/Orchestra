namespace Orchestra.Component.Broadcast.Exception;

public class InvalidArgumentException(string message, System.Exception? innerException = null)
    : BroadcastException(message, innerException);