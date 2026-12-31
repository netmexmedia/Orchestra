namespace Orchestra.Contracts.Lock.Exception;

public class InvalidTtlException(string message)
    : ArgumentOutOfRangeException(nameof(message), message), ILockException
{
}