namespace Orchestra.Component.Process.Exception;

public class RuntimeException : System.Exception, IException
{
    public RuntimeException(string message) : base(message)
    {
    }

    public RuntimeException(string message, System.Exception innerException) : base(message, innerException)
    {
    }
}