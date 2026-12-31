namespace Orchestra.Component.Broadcast.Exception;

public class BroadcastException(string message, System.Exception? innerException = null)
    : Orchestra.Contracts.Broadcast.Exception.BroadcastException(message, innerException), IBroadcastException;