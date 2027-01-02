using Orchestra.Component.Lock.Store;
using Orchestra.Contracts.Lock;
using Orchestra.Contracts.Lock.Exception;

namespace Orchestra.Component.Lock;

public sealed class Lock : ILock
{
    private readonly Key _key;
    private readonly IPersistingStore _store;
    private readonly TimeSpan? _ttl;
    private readonly bool _autoRelease;
    private readonly SemaphoreSlim _operationGate = new(1, 1);
    private volatile bool _dirty;

    public Lock(
        Key key,
        IPersistingStore store,
        TimeSpan? ttl = null,
        bool autoRelease = true)
    {
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(store);

        if (ttl.HasValue && ttl.Value <= TimeSpan.Zero)
        {
            throw new InvalidTtlException("Lock TTL must be greater than TimeSpan.Zero.");
        }

        _key = key;
        _store = store;
        _ttl = ttl;
        _autoRelease = autoRelease;
    }

    public string Resource => _key.Resource;

    public bool IsAcquired => _dirty && !_key.IsExpired;

    public TimeSpan? RemainingLifetime => IsAcquired ? _key.RemainingLifetime : null;

    public async Task<bool> AcquireAsync(bool blocking = false, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        await _operationGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            // Symfony semantics: re-acquiring a lock already held by this instance refreshes its TTL.
            if (IsAcquired)
            {
                await RefreshInternalAsync(_ttl, cancellationToken).ConfigureAwait(false);
                return true;
            }

            _key.ClearLifetime();
            if (_ttl.HasValue)
            {
                _key.ResetLifetime(_ttl.Value);
            }

            if (blocking)
            {
                if (_store is IBlockingStore blockingStore)
                {
                    await blockingStore.WaitAndSaveAsync(_key, cancellationToken).ConfigureAwait(false);
                }
                else
                {
                    var retryStore = new RetryTillSaveStore(_store);
                    await retryStore.WaitAndSaveAsync(_key, cancellationToken).ConfigureAwait(false);
                }
            }
            else
            {
                await _store.SaveAsync(_key, cancellationToken).ConfigureAwait(false);
            }

            if (_ttl.HasValue)
            {
                await _store.PutOffExpirationAsync(_key, _ttl.Value, cancellationToken).ConfigureAwait(false);
            }

            _dirty = true;
            return true;
        }
        catch (LockConflictedException) when (!blocking)
        {
            _dirty = false;
            _key.ClearLifetime();
            return false;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (LockException)
        {
            _dirty = false;
            throw;
        }
        catch (System.Exception ex)
        {
            _dirty = false;
            throw new LockAcquiringException(Resource, $"Unexpected error acquiring lock for resource \"{Resource}\".", ex);
        }
        finally
        {
            _operationGate.Release();
        }
    }

    public async Task AcquireOrThrowAsync(bool blocking = false, CancellationToken cancellationToken = default)
    {
        if (!await AcquireAsync(blocking, cancellationToken).ConfigureAwait(false))
        {
            throw new LockConflictedException(Resource);
        }
    }

    public async Task RefreshAsync(TimeSpan? ttl = null, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (ttl.HasValue && ttl.Value <= TimeSpan.Zero)
        {
            throw new InvalidTtlException("Lock TTL must be greater than TimeSpan.Zero.");
        }

        await _operationGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await RefreshInternalAsync(ttl ?? _ttl, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _operationGate.Release();
        }
    }

    public async Task ReleaseAsync(CancellationToken cancellationToken = default)
    {
        await _operationGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (!_dirty)
            {
                return;
            }

            try
            {
                await _store.DeleteAsync(_key, cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (LockException)
            {
                throw;
            }
            catch (System.Exception ex)
            {
                throw new LockReleasingException(Resource, $"Unexpected error releasing lock for resource \"{Resource}\".", ex);
            }
            finally
            {
                _dirty = false;
                _key.ClearLifetime();
            }
        }
        finally
        {
            _operationGate.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_autoRelease && _dirty)
        {
            try
            {
                await ReleaseAsync().ConfigureAwait(false);
            }
            catch
            {
                // Suppress release failures during disposal, matching Symfony's Lock::__destruct().
            }
        }

        _operationGate.Dispose();
    }

    private async Task RefreshInternalAsync(TimeSpan? effectiveTtl, CancellationToken cancellationToken)
    {
        if (!_dirty)
        {
            throw new LockExpiredException(Resource);
        }

        if (_key.IsExpired)
        {
            _dirty = false;
            _key.ClearLifetime();
            throw new LockExpiredException(Resource);
        }

        if (effectiveTtl.HasValue)
        {
            _key.ResetLifetime(effectiveTtl.Value);
            await _store.PutOffExpirationAsync(_key, effectiveTtl.Value, cancellationToken).ConfigureAwait(false);
        }
        else if (!await _store.ExistsAsync(_key, cancellationToken).ConfigureAwait(false))
        {
            _dirty = false;
            _key.ClearLifetime();
            throw new LockExpiredException(Resource);
        }
    }
}
