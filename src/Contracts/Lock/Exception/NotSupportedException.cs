namespace Orchestra.Contracts.Lock.Exception;

public class NotSupportedException(string message)
    : LockException(message)
{
}