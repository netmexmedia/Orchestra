using System.Collections.Concurrent;
using Orchestra.Contracts.Lock.Exception;

namespace Orchestra.Component.Lock.Store;

public sealed class InMemoryStore : IPersistingStore
{
    private sealed record Entry(Guid Token, DateTimeOffset ExpiresAt);

    private readonly string _stateKey = $"{nameof(InMemoryStore)}_{Guid.NewGuid():N}";
    private readonly ConcurrentDictionary<string, Entry> _entries = new(StringComparer.Ordinal);
    private readonly TimeProvider _timeProvider;
    private readonly TimeSpan _initialTtl;

    public InMemoryStore(TimeProvider? timeProvider = null, TimeSpan? initialTtl = null)
    {
        if (initialTtl.HasValue && initialTtl.Value <= TimeSpan.Zero)
        {
            throw new InvalidTtlException("Initial TTL must be greater than TimeSpan.Zero.");
        }

        _timeProvider = timeProvider ?? TimeProvider.System;
        _initialTtl = initialTtl ?? TimeSpan.FromSeconds(LockConstants.DefaultTtlSeconds);
    }

    public Task SaveAsync(Key key, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(key);
        cancellationToken.ThrowIfCancellationRequested();

        var token = GetOrCreateToken(key);
        var effectiveTtl = key.RemainingLifetime is { } remaining && remaining > TimeSpan.Zero
            ? remaining
            : _initialTtl;

        while (true)
        {
            var now = _timeProvider.GetUtcNow();
            var candidate = new Entry(token, now.Add(effectiveTtl));

            if (_entries.TryGetValue(key.Resource, out var existing))
            {
                if (existing.ExpiresAt > now && existing.Token != token)
                {
                    throw new LockConflictedException(key.Resource);
                }

                if (_entries.TryUpdate(key.Resource, candidate, existing))
                {
                    key.ReduceLifetime(effectiveTtl);
                    return Task.CompletedTask;
                }
            }
            else if (_entries.TryAdd(key.Resource, candidate))
            {
                key.ReduceLifetime(effectiveTtl);
                return Task.CompletedTask;
            }
        }
    }

    public Task PutOffExpirationAsync(Key key, TimeSpan ttl, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(key);
        cancellationToken.ThrowIfCancellationRequested();

        if (ttl <= TimeSpan.Zero)
        {
            throw new InvalidTtlException("Lock TTL must be greater than TimeSpan.Zero.");
        }

        if (!key.TryGetState<Guid>(_stateKey, out var token))
        {
            throw new LockExpiredException(key.Resource);
        }

        while (true)
        {
            var now = _timeProvider.GetUtcNow();
            if (!_entries.TryGetValue(key.Resource, out var existing))
            {
                throw new LockExpiredException(key.Resource);
            }

            if (existing.ExpiresAt <= now)
            {
                _entries.TryRemove(new KeyValuePair<string, Entry>(key.Resource, existing));
                throw new LockExpiredException(key.Resource);
            }

            if (existing.Token != token)
            {
                throw new LockConflictedException(key.Resource);
            }

            var updated = new Entry(token, now.Add(ttl));
            if (_entries.TryUpdate(key.Resource, updated, existing))
            {
                key.ResetLifetime(ttl);
                return Task.CompletedTask;
            }
        }
    }

    public Task DeleteAsync(Key key, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(key);
        cancellationToken.ThrowIfCancellationRequested();

        if (!key.TryGetState<Guid>(_stateKey, out var token))
        {
            return Task.CompletedTask;
        }

        while (_entries.TryGetValue(key.Resource, out var existing) && existing.Token == token)
        {
            if (_entries.TryRemove(new KeyValuePair<string, Entry>(key.Resource, existing)))
            {
                break;
            }
        }

        key.RemoveState(_stateKey);
        return Task.CompletedTask;
    }

    public Task<bool> ExistsAsync(Key key, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(key);
        cancellationToken.ThrowIfCancellationRequested();

        if (!key.TryGetState<Guid>(_stateKey, out var token))
        {
            return Task.FromResult(false);
        }

        var now = _timeProvider.GetUtcNow();
        if (_entries.TryGetValue(key.Resource, out var existing))
        {
            if (existing.ExpiresAt <= now)
            {
                _entries.TryRemove(new KeyValuePair<string, Entry>(key.Resource, existing));
                return Task.FromResult(false);
            }

            return Task.FromResult(existing.Token == token);
        }

        return Task.FromResult(false);
    }

    public int Prune()
    {
        var now = _timeProvider.GetUtcNow();
        var removed = 0;

        foreach (var pair in _entries)
        {
            if (pair.Value.ExpiresAt <= now && _entries.TryRemove(pair))
            {
                removed++;
            }
        }

        return removed;
    }

    private Guid GetOrCreateToken(Key key)
    {
        if (key.TryGetState<Guid>(_stateKey, out var existing))
        {
            return existing;
        }

        var created = Guid.NewGuid();
        key.SetState(_stateKey, created);
        return created;
    }
}
