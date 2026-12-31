namespace Orchestra.Component.Filesystem.Exception;

public class RuntimeException : System.Exception, IException
{
    public RuntimeException(string message, System.Exception? innerException = null)
        : base(message, innerException)
    {
    }
}