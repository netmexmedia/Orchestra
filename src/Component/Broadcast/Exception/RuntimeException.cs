namespace Orchestra.Component.Broadcast.Exception;

public class RuntimeException(string message, System.Exception? innerException = null)
    : BroadcastException(message, innerException);