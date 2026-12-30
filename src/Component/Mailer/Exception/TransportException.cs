namespace Orchestra.Component.Mailer.Exception;

public class TransportException(string message, System.Exception? innerException = null, string debug = "")
    : MailerException(message, innerException)
{
    public string Debug { get; private set; } = debug ?? string.Empty;

    public void AppendDebug(string text)
    {
        if (!string.IsNullOrEmpty(text))
        {
            Debug += text;
        }
    }
}