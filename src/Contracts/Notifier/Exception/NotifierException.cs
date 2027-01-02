namespace Orchestra.Contracts.Notifier.Exception;

public class NotifierException : System.Exception, INotifierException
{
    public NotifierException(string message, System.Exception? innerException = null)
        : base(message, innerException)
    {
    }
}