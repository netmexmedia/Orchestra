namespace Orchestra.Contracts.Lock.Exception;

public class LockReleasingException : LockException
{
    public string Resource { get; }

    public LockReleasingException(string resource, string message)
        : base(message)
    {
        Resource = resource;
    }

    public LockReleasingException(string resource, string message, System.Exception innerException)
        : base(message, innerException)
    {
        Resource = resource;
    }
}