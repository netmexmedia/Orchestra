namespace Orchestra.Contracts.Lock.Exception;

public class LockException : InvalidOperationException, ILockException
{
    public LockException(string message)
        : base(message)
    {
    }

    public LockException(string message, System.Exception innerException)
        : base(message, innerException)
    {
    }
}