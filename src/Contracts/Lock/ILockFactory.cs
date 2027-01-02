namespace Orchestra.Contracts.Lock;

public interface ILockFactory
{
    ILock CreateLock(string resource, TimeSpan? ttl = null, bool autoRelease = true);
}