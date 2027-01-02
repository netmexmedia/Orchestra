namespace Orchestra.Component.Process.Exception;

public class InvalidArgumentException : System.ArgumentException, IException
{
    public InvalidArgumentException(string message) : base(message)
    {
    }

    public InvalidArgumentException(string message, string paramName) : base(message, paramName)
    {
    }
}