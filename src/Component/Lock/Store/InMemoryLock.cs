using System.Collections.Concurrent;
using Orchestra.Contracts.Lock;

namespace Orchestra.Component.Lock.Store;

sealed class InMemoryLock(string resource, TimeSpan ttl, ConcurrentDictionary<string, DateTimeOffset> store) : ILock
{
    public string Resource { get; } = resource;
    public bool IsAcquired { get; private set; }

    public Task<bool> AcquireAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        var expiresAt = now.Add(ttl);

        while (true)
        {
            if (store.TryGetValue(Resource, out var existingExpiry))
            {
                if (existingExpiry > now)
                    return Task.FromResult(false);

                if (store.TryUpdate(Resource, expiresAt, existingExpiry))
                {
                    IsAcquired = true;
                    return Task.FromResult(true);
                }
            }
            else if (store.TryAdd(Resource, expiresAt))
            {
                IsAcquired = true;
                return Task.FromResult(true);
            }
        }
    }

    public Task ReleaseAsync(CancellationToken cancellationToken = default)
    {
        if (IsAcquired)
        {
            store.TryRemove(Resource, out _);
            IsAcquired = false;
        }
        return Task.CompletedTask;
    }

    public ValueTask DisposeAsync() => new(ReleaseAsync());
}