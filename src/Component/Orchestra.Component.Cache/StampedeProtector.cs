using System.Collections.Concurrent;
using System.Diagnostics;
using Orchestra.Contracts.Cache;
using Orchestra.Contracts.Cache.Exception;

namespace Orchestra.Component.Cache;

/// <summary>
/// Implements Symfony's probabilistic early expiration (XFetch algorithm) and
/// in-process single-flight per-key concurrency deduplication to prevent cache stampedes.
/// </summary>
internal sealed class StampedeProtector
{
    private sealed class KeyLockEntry
    {
        public readonly SemaphoreSlim Semaphore = new(1, 1);
        public int RefCount;
    }

    private readonly ConcurrentDictionary<string, KeyLockEntry> _locks = new(StringComparer.Ordinal);
    private readonly TimeProvider _timeProvider;

    public StampedeProtector(TimeProvider? timeProvider = null)
    {
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public T Get<T>(
        ICacheItemPool pool,
        string key,
        Func<ICacheItem, T> callback,
        double? beta,
        TimeSpan? defaultLifetime)
    {
        CacheKeyValidator.ValidateKey(key);
        ArgumentNullException.ThrowIfNull(callback);

        var effectiveBeta = ValidateBeta(beta);

        var item = pool.GetItem(key);
        if (item.IsHit && !ShouldRecomputeEarly(item, effectiveBeta))
        {
            return item.Get<T>()!;
        }

        var entry = AcquireLockEntry(key);
        try
        {
            entry.Semaphore.Wait();
            try
            {
                item = pool.GetItem(key);
                if (item.IsHit && !ShouldRecomputeEarly(item, effectiveBeta))
                {
                    return item.Get<T>()!;
                }

                return ComputeAndSave(pool, key, callback, defaultLifetime);
            }
            finally
            {
                entry.Semaphore.Release();
            }
        }
        finally
        {
            ReleaseLockEntry(key, entry);
        }
    }

    public async Task<T> GetAsync<T>(
        ICacheItemPool pool,
        string key,
        Func<ICacheItem, CancellationToken, Task<T>> callback,
        double? beta,
        TimeSpan? defaultLifetime,
        CancellationToken cancellationToken)
    {
        CacheKeyValidator.ValidateKey(key);
        ArgumentNullException.ThrowIfNull(callback);
        cancellationToken.ThrowIfCancellationRequested();

        var effectiveBeta = ValidateBeta(beta);

        var item = await pool.GetItemAsync(key, cancellationToken).ConfigureAwait(false);
        if (item.IsHit && !ShouldRecomputeEarly(item, effectiveBeta))
        {
            return item.Get<T>()!;
        }

        var entry = AcquireLockEntry(key);
        try
        {
            await entry.Semaphore.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                item = await pool.GetItemAsync(key, cancellationToken).ConfigureAwait(false);
                if (item.IsHit && !ShouldRecomputeEarly(item, effectiveBeta))
                {
                    return item.Get<T>()!;
                }

                return await ComputeAndSaveAsync(pool, key, callback, defaultLifetime, cancellationToken)
                    .ConfigureAwait(false);
            }
            finally
            {
                entry.Semaphore.Release();
            }
        }
        finally
        {
            ReleaseLockEntry(key, entry);
        }
    }

    private T ComputeAndSave<T>(
        ICacheItemPool pool,
        string key,
        Func<ICacheItem, T> callback,
        TimeSpan? defaultLifetime)
    {
        var freshItem = CacheItem.CreateMiss(key, _timeProvider);
        if (defaultLifetime.HasValue)
        {
            freshItem.ExpiresAfter(defaultLifetime.Value);
        }

        var start = Stopwatch.GetTimestamp();
        var value = callback(freshItem);
        var deltaSeconds = Stopwatch.GetElapsedTime(start).TotalSeconds;

        freshItem.Set(value);
        AttachXFetchMetadata(freshItem, deltaSeconds);
        pool.Save(freshItem);

        return value;
    }

    private async Task<T> ComputeAndSaveAsync<T>(
        ICacheItemPool pool,
        string key,
        Func<ICacheItem, CancellationToken, Task<T>> callback,
        TimeSpan? defaultLifetime,
        CancellationToken cancellationToken)
    {
        var freshItem = CacheItem.CreateMiss(key, _timeProvider);
        if (defaultLifetime.HasValue)
        {
            freshItem.ExpiresAfter(defaultLifetime.Value);
        }

        var start = Stopwatch.GetTimestamp();
        var value = await callback(freshItem, cancellationToken).ConfigureAwait(false);
        var deltaSeconds = Stopwatch.GetElapsedTime(start).TotalSeconds;

        freshItem.Set(value);
        AttachXFetchMetadata(freshItem, deltaSeconds);
        await pool.SaveAsync(freshItem, cancellationToken).ConfigureAwait(false);

        return value;
    }

    private void AttachXFetchMetadata(CacheItem item, double deltaSeconds)
    {
        var meta = new Dictionary<string, object?>(item.Metadata, StringComparer.Ordinal)
        {
            [CacheMetadataKeys.CreationTime] = _timeProvider.GetUtcNow().ToUnixTimeMilliseconds() / 1000.0,
            [CacheMetadataKeys.ComputeDuration] = deltaSeconds
        };

        if (item.Expiry.HasValue)
        {
            meta[CacheMetadataKeys.Expiry] = item.Expiry.Value.ToUnixTimeMilliseconds() / 1000.0;
        }

        if (item.PendingTags.Count > 0)
        {
            meta[CacheMetadataKeys.Tags] = item.PendingTags.ToArray();
        }

        item.Metadata = meta;
    }

    private bool ShouldRecomputeEarly(ICacheItem item, double beta)
    {
        if (double.IsPositiveInfinity(beta))
        {
            return true;
        }

        if (beta <= 0.0 || item is not CacheItem concrete)
        {
            return false;
        }

        if (!concrete.Expiry.HasValue)
        {
            return false;
        }

        if (!concrete.Metadata.TryGetValue(CacheMetadataKeys.ComputeDuration, out var rawDelta) ||
            !TryConvertToDouble(rawDelta, out var delta) ||
            delta <= 0.0)
        {
            return false;
        }

        var expirySeconds = concrete.Expiry.Value.ToUnixTimeMilliseconds() / 1000.0;
        var nowSeconds = _timeProvider.GetUtcNow().ToUnixTimeMilliseconds() / 1000.0;

        var sample = Random.Shared.NextDouble();
        if (sample <= double.Epsilon)
        {
            sample = double.Epsilon;
        }

        var threshold = expirySeconds + beta * delta * Math.Log(sample);
        return nowSeconds >= threshold;
    }

    private static double ValidateBeta(double? beta)
    {
        var effective = beta ?? 1.0;
        if (double.IsNaN(effective) || effective < 0.0)
        {
            throw new InvalidCacheArgumentException($"Beta must be >= 0 or +Infinity, got {effective}.");
        }

        return effective;
    }

    private static bool TryConvertToDouble(object? value, out double result)
    {
        switch (value)
        {
            case double d:
                result = d;
                return true;
            case float f:
                result = f;
                return true;
            case decimal m:
                result = (double)m;
                return true;
            case long l:
                result = l;
                return true;
            case int i:
                result = i;
                return true;
            case System.Text.Json.JsonElement je when je.ValueKind == System.Text.Json.JsonValueKind.Number:
                return je.TryGetDouble(out result);
            default:
                result = 0;
                return false;
        }
    }

    private KeyLockEntry AcquireLockEntry(string key)
    {
        while (true)
        {
            var entry = _locks.GetOrAdd(key, static _ => new KeyLockEntry());
            lock (entry)
            {
                if (entry.RefCount >= 0)
                {
                    entry.RefCount++;
                    return entry;
                }
            }
        }
    }

    private void ReleaseLockEntry(string key, KeyLockEntry entry)
    {
        var shouldDispose = false;
        lock (entry)
        {
            entry.RefCount--;
            if (entry.RefCount == 0)
            {
                entry.RefCount = -1;
                _locks.TryRemove(new KeyValuePair<string, KeyLockEntry>(key, entry));
                shouldDispose = true;
            }
        }

        if (shouldDispose)
        {
            entry.Semaphore.Dispose();
        }
    }
}
