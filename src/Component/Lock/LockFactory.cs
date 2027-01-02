using Orchestra.Component.Lock.Store;
using Orchestra.Contracts.Lock;
using Orchestra.Contracts.Lock.Exception;

namespace Orchestra.Component.Lock;

public class LockFactory : ILockFactory
{
    private readonly IPersistingStore _store;
    private readonly TimeProvider _timeProvider;

    public LockFactory(IPersistingStore store, TimeProvider? timeProvider = null)
    {
        ArgumentNullException.ThrowIfNull(store);
        _store = store;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public ILock CreateLock(string resource, TimeSpan? ttl = null, bool autoRelease = true)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(resource);

        var effectiveTtl = ttl ?? TimeSpan.FromSeconds(LockConstants.DefaultTtlSeconds);
        if (effectiveTtl <= TimeSpan.Zero)
        {
            throw new InvalidTtlException("Lock TTL must be greater than TimeSpan.Zero.");
        }

        var key = new Key(resource, _timeProvider);
        return new Lock(key, _store, effectiveTtl, autoRelease);
    }

    /// <summary>
    /// Creates a lock using an existing <see cref="Key"/> instance (for shared/re-entrant key handoff).
    /// </summary>
    public ILock CreateLockFromKey(Key key, TimeSpan? ttl = null, bool autoRelease = true)
    {
        ArgumentNullException.ThrowIfNull(key);

        var effectiveTtl = ttl ?? TimeSpan.FromSeconds(LockConstants.DefaultTtlSeconds);
        if (effectiveTtl <= TimeSpan.Zero)
        {
            throw new InvalidTtlException("Lock TTL must be greater than TimeSpan.Zero.");
        }

        return new Lock(key, _store, effectiveTtl, autoRelease);
    }
}