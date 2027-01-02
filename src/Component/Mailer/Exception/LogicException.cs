namespace Orchestra.Component.Mailer.Exception;

public class LogicException(string message, System.Exception? innerException = null)
    : MailerException(message, innerException);