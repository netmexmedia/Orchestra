namespace Orchestra.Component.HttpFoundation.Exception;

public class InvalidRedirectException : HttpFoundationException
{
    public InvalidRedirectException(string message)
        : base(message)
    {
    }
}