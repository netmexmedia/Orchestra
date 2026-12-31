using Orchestra.Component.Lock.Strategy;
using Orchestra.Contracts.Lock.Exception;

namespace Orchestra.Component.Lock.Store;

public sealed class CombinedStore : IPersistingStore
{
    private readonly IReadOnlyList<IPersistingStore> _stores;
    private readonly IStrategy _strategy;

    public CombinedStore(IEnumerable<IPersistingStore> stores, IStrategy strategy)
    {
        ArgumentNullException.ThrowIfNull(stores);
        ArgumentNullException.ThrowIfNull(strategy);

        var materialized = stores.ToArray();
        if (materialized.Length == 0)
        {
            throw new ArgumentException("CombinedStore requires at least one underlying store.", nameof(stores));
        }

        if (materialized.Any(static s => s is null))
        {
            throw new ArgumentException("CombinedStore cannot contain null store entries.", nameof(stores));
        }

        _stores = materialized;
        _strategy = strategy;
    }

    public async Task SaveAsync(Key key, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(key);
        cancellationToken.ThrowIfCancellationRequested();

        var succeeded = new List<IPersistingStore>(_stores.Count);
        var failures = 0;

        foreach (var store in _stores)
        {
            try
            {
                await store.SaveAsync(key, cancellationToken).ConfigureAwait(false);
                succeeded.Add(store);
            }
            catch (OperationCanceledException)
            {
                await RollbackAsync(succeeded, key).ConfigureAwait(false);
                throw;
            }
            catch
            {
                failures++;
                if (!_strategy.CanBeMet(failures, _stores.Count))
                {
                    await RollbackAsync(succeeded, key).ConfigureAwait(false);
                    throw new LockConflictedException(key.Resource);
                }
            }
        }

        if (!_strategy.IsMet(succeeded.Count, _stores.Count))
        {
            await RollbackAsync(succeeded, key).ConfigureAwait(false);
            throw new LockConflictedException(key.Resource);
        }
    }

    public async Task PutOffExpirationAsync(Key key, TimeSpan ttl, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(key);
        cancellationToken.ThrowIfCancellationRequested();

        if (ttl <= TimeSpan.Zero)
        {
            throw new InvalidTtlException("Lock TTL must be greater than TimeSpan.Zero.");
        }

        var successes = 0;
        var failures = 0;

        foreach (var store in _stores)
        {
            try
            {
                await store.PutOffExpirationAsync(key, ttl, cancellationToken).ConfigureAwait(false);
                successes++;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch
            {
                failures++;
                if (!_strategy.CanBeMet(failures, _stores.Count))
                {
                    await RollbackAsync(_stores, key).ConfigureAwait(false);
                    throw new LockExpiredException(key.Resource);
                }
            }
        }

        if (!_strategy.IsMet(successes, _stores.Count))
        {
            await RollbackAsync(_stores, key).ConfigureAwait(false);
            throw new LockExpiredException(key.Resource);
        }
    }

    public async Task DeleteAsync(Key key, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(key);
        cancellationToken.ThrowIfCancellationRequested();

        List<System.Exception>? errors = null;
        foreach (var store in _stores)
        {
            try
            {
                await store.DeleteAsync(key, cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (System.Exception ex)
            {
                errors ??= [];
                errors.Add(ex);
            }
        }

        if (errors is { Count: > 0 })
        {
            throw new LockReleasingException(
                key.Resource,
                $"One or more stores failed while releasing lock \"{key.Resource}\".",
                new AggregateException(errors));
        }
    }

    public async Task<bool> ExistsAsync(Key key, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(key);
        cancellationToken.ThrowIfCancellationRequested();

        var successes = 0;
        var failures = 0;

        foreach (var store in _stores)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (await store.ExistsAsync(key, cancellationToken).ConfigureAwait(false))
            {
                successes++;
                if (_strategy.IsMet(successes, _stores.Count))
                {
                    return true;
                }
            }
            else
            {
                failures++;
                if (!_strategy.CanBeMet(failures, _stores.Count))
                {
                    return false;
                }
            }
        }

        return _strategy.IsMet(successes, _stores.Count);
    }

    private static async Task RollbackAsync(IEnumerable<IPersistingStore> stores, Key key)
    {
        foreach (var store in stores)
        {
            try
            {
                await store.DeleteAsync(key, CancellationToken.None).ConfigureAwait(false);
            }
            catch
            {
                // Best-effort rollback on partial failure.
            }
        }
    }
}
