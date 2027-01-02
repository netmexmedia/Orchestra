namespace Orchestra.Component.Notifier.Exception;

public class LogicException(string message, System.Exception? innerException = null)
    : NotifierException(message, innerException);