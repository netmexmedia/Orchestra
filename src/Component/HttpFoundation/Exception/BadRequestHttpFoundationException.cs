namespace Orchestra.Component.HttpFoundation.Exception;

public class BadRequestHttpFoundationException : HttpFoundationException
{
    public BadRequestHttpFoundationException(string message)
        : base(message)
    {
    }

    public BadRequestHttpFoundationException(string message, System.Exception innerException)
        : base(message, innerException)
    {
    }
}