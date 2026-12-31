using System.Diagnostics;

namespace Orchestra.Component.Lock.Store;

public sealed class TraceableStore : IBlockingStore
{
    private readonly IPersistingStore _inner;
    private readonly TimeProvider _timeProvider;
    private readonly System.Threading.Lock _sync = new();
    private readonly List<LockTraceEntry> _traces = [];

    public TraceableStore(IPersistingStore inner, TimeProvider? timeProvider = null)
    {
        ArgumentNullException.ThrowIfNull(inner);
        _inner = inner;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public IReadOnlyList<LockTraceEntry> Traces
    {
        get
        {
            lock (_sync)
            {
                return [.. _traces];
            }
        }
    }

    public void ClearTraces()
    {
        lock (_sync)
        {
            _traces.Clear();
        }
    }

    public Task SaveAsync(Key key, CancellationToken cancellationToken = default)
        => TraceAsync("Save", key, ct => _inner.SaveAsync(key, ct), cancellationToken);

    public Task WaitAndSaveAsync(Key key, CancellationToken cancellationToken = default)
        => TraceAsync("WaitAndSave", key, ct =>
        {
            var blocking = _inner as IBlockingStore ?? new RetryTillSaveStore(_inner);
            return blocking.WaitAndSaveAsync(key, ct);
        }, cancellationToken);

    public Task PutOffExpirationAsync(Key key, TimeSpan ttl, CancellationToken cancellationToken = default)
        => TraceAsync("PutOffExpiration", key, ct => _inner.PutOffExpirationAsync(key, ttl, ct), cancellationToken);

    public Task DeleteAsync(Key key, CancellationToken cancellationToken = default)
        => TraceAsync("Delete", key, ct => _inner.DeleteAsync(key, ct), cancellationToken);

    public Task<bool> ExistsAsync(Key key, CancellationToken cancellationToken = default)
        => TraceAsync("Exists", key, ct => _inner.ExistsAsync(key, ct), cancellationToken);

    private async Task TraceAsync(string operation, Key key, Func<CancellationToken, Task> action, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(key);
        var start = Stopwatch.GetTimestamp();
        var timestamp = _timeProvider.GetUtcNow();

        try
        {
            await action(cancellationToken).ConfigureAwait(false);
            Record(new LockTraceEntry(operation, key.Resource, true, Stopwatch.GetElapsedTime(start), timestamp));
        }
        catch (System.Exception ex)
        {
            Record(new LockTraceEntry(operation, key.Resource, false, Stopwatch.GetElapsedTime(start), timestamp, ex.Message));
            throw;
        }
    }

    private async Task<T> TraceAsync<T>(string operation, Key key, Func<CancellationToken, Task<T>> action, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(key);
        var start = Stopwatch.GetTimestamp();
        var timestamp = _timeProvider.GetUtcNow();

        try
        {
            var result = await action(cancellationToken).ConfigureAwait(false);
            Record(new LockTraceEntry(operation, key.Resource, true, Stopwatch.GetElapsedTime(start), timestamp));
            return result;
        }
        catch (System.Exception ex)
        {
            Record(new LockTraceEntry(operation, key.Resource, false, Stopwatch.GetElapsedTime(start), timestamp, ex.Message));
            throw;
        }
    }

    private void Record(LockTraceEntry entry)
    {
        lock (_sync)
        {
            _traces.Add(entry);
        }
    }
}
