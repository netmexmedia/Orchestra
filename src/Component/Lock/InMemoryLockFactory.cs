using System.Collections.Concurrent;
using Orchestra.Component.Lock.Store;
using Orchestra.Contracts.Lock;

namespace Orchestra.Component.Lock;

public class InMemoryLockFactory : ILockFactory
{
    private readonly ConcurrentDictionary<string, DateTimeOffset> _locks = new(StringComparer.Ordinal);

    public ILock CreateLock(string resource, TimeSpan? ttl = null)
        => new InMemoryLock(resource, ttl ?? TimeSpan.FromSeconds(30), _locks);
}