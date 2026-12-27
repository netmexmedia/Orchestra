using System.Collections.Concurrent;
using Orchestra.Contracts.Lock;

namespace Orchestra.Component.Lock.Store;

internal sealed class InMemoryLock(
    string resource,
    TimeSpan ttl,
    ConcurrentDictionary<string, LockEntry> store,
    TimeProvider timeProvider) : ILock
{
    private LockEntry? _ownedEntry;

    public string Resource { get; } = resource;
    public bool IsAcquired => _ownedEntry is not null && _ownedEntry.ExpiresAt > timeProvider.GetUtcNow();

    public Task<bool> AcquireAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var now = timeProvider.GetUtcNow();
        var candidate = new LockEntry(Guid.NewGuid(), now.Add(ttl));

        while (true)
        {
            if (store.TryGetValue(Resource, out var existing))
            {
                if (existing.ExpiresAt > now)
                    return Task.FromResult(false);

                if (store.TryUpdate(Resource, candidate, existing))
                {
                    _ownedEntry = candidate;
                    return Task.FromResult(true);
                }
            }
            else if (store.TryAdd(Resource, candidate))
            {
                _ownedEntry = candidate;
                return Task.FromResult(true);
            }
        }
    }

    public Task ReleaseAsync(CancellationToken cancellationToken = default)
    {
        if (_ownedEntry is { } entry)
        {
            store.TryRemove(new KeyValuePair<string, LockEntry>(Resource, entry));
            _ownedEntry = null;
        }

        return Task.CompletedTask;
    }

    public ValueTask DisposeAsync() => new(ReleaseAsync());
}