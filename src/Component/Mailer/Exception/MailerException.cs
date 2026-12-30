namespace Orchestra.Component.Mailer.Exception;

public class MailerException(string message, System.Exception? innerException = null)
    : InvalidOperationException(message, innerException), IMailerException;