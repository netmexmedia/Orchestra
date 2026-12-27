namespace Orchestra.Component.Lock.Exception;

public class LockExpiredException(string resource)
    : InvalidOperationException($"Lock for resource \"{resource}\" has expired."), ILockException
{
    public string Resource { get; } = resource;
}