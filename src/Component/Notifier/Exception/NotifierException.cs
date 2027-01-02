namespace Orchestra.Component.Notifier.Exception;

public class NotifierException(string message, System.Exception? innerException = null)
    : Orchestra.Contracts.Notifier.Exception.NotifierException(message, innerException), INotifierException;