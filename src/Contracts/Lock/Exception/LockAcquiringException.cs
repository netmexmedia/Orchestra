namespace Orchestra.Contracts.Lock.Exception;

public class LockAcquiringException : LockException
{
    public string Resource { get; }

    public LockAcquiringException(string resource, string message)
        : base(message)
    {
        Resource = resource;
    }

    public LockAcquiringException(string resource, string message, System.Exception innerException)
        : base(message, innerException)
    {
        Resource = resource;
    }
}