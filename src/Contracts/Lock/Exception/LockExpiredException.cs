namespace Orchestra.Contracts.Lock.Exception;

public class LockExpiredException(string resource)
    : LockException($"Lock for resource \"{resource}\" has expired.")
{
    public string Resource { get; } = resource;
}