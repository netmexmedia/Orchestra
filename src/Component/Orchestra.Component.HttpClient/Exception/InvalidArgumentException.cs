namespace Orchestra.Component.HttpClient.Exception;

public sealed class InvalidArgumentException : System.ArgumentException
{
    public InvalidArgumentException(string message, string? paramName = null, System.Exception? innerException = null)
        : base(message, paramName, innerException)
    {
    }
}