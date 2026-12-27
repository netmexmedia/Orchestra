namespace Orchestra.Component.Notifier.Exception;

public class NotifierTransportException(string message, System.Exception? innerException = null)
    : InvalidOperationException(message, innerException), INotifierException;