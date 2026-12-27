namespace Orchestra.Component.Lock.Exception;

public class LockConflictedException(string resource)
    : InvalidOperationException($"Failed to acquire lock for resource \"{resource}\"."), ILockException
{
    public string Resource { get; } = resource;
}