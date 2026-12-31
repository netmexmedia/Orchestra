namespace Orchestra.Component.Process.Exception;

public class LogicException : System.Exception, IException
{
    public LogicException(string message) : base(message)
    {
    }

    public LogicException(string message, System.Exception innerException) : base(message, innerException)
    {
    }
}