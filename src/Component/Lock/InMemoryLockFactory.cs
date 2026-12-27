using System.Collections.Concurrent;
using Orchestra.Component.Lock.Store;
using Orchestra.Contracts.Lock;

namespace Orchestra.Component.Lock;

public class InMemoryLockFactory(TimeProvider? timeProvider) : ILockFactory
{
    private readonly ConcurrentDictionary<string, LockEntry> _locks = new(StringComparer.Ordinal);
    private readonly TimeProvider _timeProvider = timeProvider ?? TimeProvider.System;

    public InMemoryLockFactory()
        : this(null)
    {
    }

    public ILock CreateLock(string resource, TimeSpan? ttl = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(resource);
        return new InMemoryLock(
            resource,
            ttl ?? TimeSpan.FromSeconds(LockConstants.DefaultTtlSeconds),
            _locks,
            _timeProvider);
    }
}