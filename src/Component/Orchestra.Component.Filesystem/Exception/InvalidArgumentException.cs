namespace Orchestra.Component.Filesystem.Exception;

public class InvalidArgumentException : System.ArgumentException, IException
{
    public InvalidArgumentException(string message, string? paramName = null, System.Exception? innerException = null)
        : base(message, paramName, innerException)
    {
    }
}