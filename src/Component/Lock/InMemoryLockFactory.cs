using Orchestra.Component.Lock.Store;

namespace Orchestra.Component.Lock;

public class InMemoryLockFactory : LockFactory
{
    public InMemoryLockFactory(TimeProvider? timeProvider = null)
        : base(new InMemoryStore(timeProvider), timeProvider)
    {
    }
}