namespace Orchestra.Component.Broadcast.Exception;

public class BroadcastException(string message, System.Exception? innerException = null)
    : InvalidOperationException(message, innerException), IBroadcastException;