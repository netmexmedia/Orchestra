namespace Orchestra.Component.Finder.Exception;

public class AccessDeniedException : UnauthorizedAccessException, IException
{
    public AccessDeniedException()
    {
    }

    public AccessDeniedException(string message)
        : base(message)
    {
    }

    public AccessDeniedException(string message, System.Exception innerException)
        : base(message, innerException)
    {
    }
}