namespace Orchestra.Component.Mailer.Exception;

public class TransportException(string message, System.Exception? innerException = null)
    : InvalidOperationException(message, innerException), IMailerException;