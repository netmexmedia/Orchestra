namespace Orchestra.Component.Notifier.Exception;

public class InvalidArgumentException(string message, System.Exception? innerException = null)
    : NotifierException(message, innerException);