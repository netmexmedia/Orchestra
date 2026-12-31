namespace Orchestra.Contracts.Lock.Exception;

public class LockConflictedException(string resource)
    : LockException($"Failed to acquire lock for resource \"{resource}\".")
{
    public string Resource { get; } = resource;
}