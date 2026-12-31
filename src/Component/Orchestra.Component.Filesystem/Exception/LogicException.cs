namespace Orchestra.Component.Filesystem.Exception;

public class LogicException : System.InvalidOperationException, IException
{
    public LogicException(string message, System.Exception? innerException = null)
        : base(message, innerException)
    {
    }
}