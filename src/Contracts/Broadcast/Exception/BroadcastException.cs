namespace Orchestra.Contracts.Broadcast.Exception;

public class BroadcastException(string message, System.Exception? innerException = null)
    : System.Exception(message, innerException), IBroadcastException;