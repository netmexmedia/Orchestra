using Orchestra.Contracts.Lock.Exception;

namespace Orchestra.Component.Lock;

public sealed class Key
{
    private readonly System.Threading.Lock _sync = new();
    private readonly Dictionary<string, object?> _state = new(StringComparer.Ordinal);
    private readonly TimeProvider _timeProvider;
    private DateTimeOffset? _expiringAt;

    public Key(string resource, TimeProvider? timeProvider = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(resource);
        Resource = resource;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public string Resource { get; }

    public TimeSpan? RemainingLifetime
    {
        get
        {
            lock (_sync)
            {
                if (_expiringAt is null)
                {
                    return null;
                }

                var remaining = _expiringAt.Value - _timeProvider.GetUtcNow();
                return remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero;
            }
        }
    }

    public bool IsExpired
    {
        get
        {
            lock (_sync)
            {
                return _expiringAt.HasValue && _expiringAt.Value <= _timeProvider.GetUtcNow();
            }
        }
    }

    public void SetState<T>(string storeName, T state)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(storeName);
        lock (_sync)
        {
            _state[storeName] = state;
        }
    }

    public T GetState<T>(string storeName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(storeName);
        lock (_sync)
        {
            if (!_state.TryGetValue(storeName, out var value))
            {
                throw new KeyNotFoundException($"No state found for store \"{storeName}\" on key \"{Resource}\".");
            }

            return (T)value!;
        }
    }

    public bool TryGetState<T>(string storeName, out T state)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(storeName);
        lock (_sync)
        {
            if (_state.TryGetValue(storeName, out var value) && value is T typed)
            {
                state = typed;
                return true;
            }

            state = default!;
            return false;
        }
    }

    public bool HasState(string storeName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(storeName);
        lock (_sync)
        {
            return _state.ContainsKey(storeName);
        }
    }

    public void RemoveState(string storeName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(storeName);
        lock (_sync)
        {
            _state.Remove(storeName);
        }
    }

    public void ReduceLifetime(TimeSpan ttl)
    {
        if (ttl <= TimeSpan.Zero)
        {
            throw new InvalidTtlException("Lock TTL must be greater than TimeSpan.Zero.");
        }

        lock (_sync)
        {
            var candidate = _timeProvider.GetUtcNow().Add(ttl);
            if (_expiringAt is null || candidate < _expiringAt.Value)
            {
                _expiringAt = candidate;
            }
        }
    }

    public void ResetLifetime(TimeSpan ttl)
    {
        if (ttl <= TimeSpan.Zero)
        {
            throw new InvalidTtlException("Lock TTL must be greater than TimeSpan.Zero.");
        }

        lock (_sync)
        {
            _expiringAt = _timeProvider.GetUtcNow().Add(ttl);
        }
    }

    public void ClearLifetime()
    {
        lock (_sync)
        {
            _expiringAt = null;
        }
    }

    public override string ToString() => Resource;
}
