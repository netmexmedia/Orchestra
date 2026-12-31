using System.Collections.Concurrent;
using Orchestra.Contracts.Lock.Exception;

namespace Orchestra.Component.Lock.Store;

public sealed class SemaphoreStore : IBlockingStore
{
    private sealed class ResourceGate
    {
        public SemaphoreSlim Semaphore { get; } = new(1, 1);
        public Guid? OwnerToken { get; set; }
    }

    private readonly string _stateKey = $"{nameof(SemaphoreStore)}_{Guid.NewGuid():N}";
    private readonly ConcurrentDictionary<string, ResourceGate> _gates = new(StringComparer.Ordinal);

    public Task SaveAsync(Key key, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(key);
        cancellationToken.ThrowIfCancellationRequested();

        var gate = _gates.GetOrAdd(key.Resource, static _ => new ResourceGate());
        var token = GetOrCreateToken(key);

        if (gate.OwnerToken == token)
        {
            return Task.CompletedTask;
        }

        if (!gate.Semaphore.Wait(0, cancellationToken))
        {
            throw new LockConflictedException(key.Resource);
        }

        gate.OwnerToken = token;
        return Task.CompletedTask;
    }

    public async Task WaitAndSaveAsync(Key key, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(key);
        cancellationToken.ThrowIfCancellationRequested();

        var gate = _gates.GetOrAdd(key.Resource, static _ => new ResourceGate());
        var token = GetOrCreateToken(key);

        if (gate.OwnerToken == token)
        {
            return;
        }

        await gate.Semaphore.WaitAsync(cancellationToken).ConfigureAwait(false);
        gate.OwnerToken = token;
    }

    public Task PutOffExpirationAsync(Key key, TimeSpan ttl, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(key);
        cancellationToken.ThrowIfCancellationRequested();

        if (ttl <= TimeSpan.Zero)
        {
            throw new InvalidTtlException("Lock TTL must be greater than TimeSpan.Zero.");
        }

        if (!ExistsInternal(key))
        {
            throw new LockExpiredException(key.Resource);
        }

        // SemaphoreStore holds locks until explicitly deleted; update key metadata only.
        key.ResetLifetime(ttl);
        return Task.CompletedTask;
    }

    public Task DeleteAsync(Key key, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(key);
        cancellationToken.ThrowIfCancellationRequested();

        if (!key.TryGetState<Guid>(_stateKey, out var token))
        {
            return Task.CompletedTask;
        }

        if (_gates.TryGetValue(key.Resource, out var gate) && gate.OwnerToken == token)
        {
            gate.OwnerToken = null;
            gate.Semaphore.Release();
        }

        key.RemoveState(_stateKey);
        return Task.CompletedTask;
    }

    public Task<bool> ExistsAsync(Key key, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(key);
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(ExistsInternal(key));
    }

    private bool ExistsInternal(Key key)
    {
        if (!key.TryGetState<Guid>(_stateKey, out var token))
        {
            return false;
        }

        return _gates.TryGetValue(key.Resource, out var gate) && gate.OwnerToken == token;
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
