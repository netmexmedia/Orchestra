namespace Orchestra.Component.HttpFoundation.Exception;

public class HttpFoundationException : InvalidOperationException, IHttpFoundationException
{
    public HttpFoundationException(string message)
        : base(message)
    {
    }

    public HttpFoundationException(string message, System.Exception innerException)
        : base(message, innerException)
    {
    }
}