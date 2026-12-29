using Orchestra.Contracts.Cache;
using Orchestra.Contracts.Cache.Exception;
using Orchestra.Contracts.Service;

namespace Orchestra.Component.Cache.Adapter;

public sealed class ChainAdapter : AbstractAdapter, IPrunableCache
{
    private readonly IReadOnlyList<ICacheItemPool> _adapters;

    public ChainAdapter(
        IEnumerable<ICacheItemPool> adapters,
        TimeSpan? defaultLifetime = null,
        TimeProvider? timeProvider = null)
        : base(defaultLifetime, timeProvider)
    {
        ArgumentNullException.ThrowIfNull(adapters);

        var list = adapters.ToList();
        if (list.Count == 0)
        {
            throw new InvalidCacheArgumentException("ChainAdapter requires at least one underlying adapter.");
        }

        if (list.Any(static a => a is null))
        {
            throw new InvalidCacheArgumentException("ChainAdapter cannot contain null adapters.");
        }

        _adapters = list;
    }

    public IReadOnlyList<ICacheItemPool> Adapters => _adapters;

    public bool Prune()
    {
        ThrowIfDisposed();
        var allSucceeded = true;
        foreach (var adapter in _adapters)
        {
            if (adapter is IPrunableCache prunable && !prunable.Prune())
            {
                allSucceeded = false;
            }
        }

        return allSucceeded;
    }

    public override void Reset()
    {
        base.Reset();
        foreach (var adapter in _adapters)
        {
            if (adapter is IResettable resettable)
            {
                resettable.Reset();
            }
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            foreach (var adapter in _adapters)
            {
                if (adapter is IDisposable disposable)
                {
                    disposable.Dispose();
                }
            }
        }

        base.Dispose(disposing);
    }

    protected override CacheItem DoGetItem(string key)
    {
        for (var i = 0; i < _adapters.Count; i++)
        {
            var item = _adapters[i].GetItem(key);
            if (!item.IsHit)
            {
                continue;
            }

            // Backfill all higher-priority adapters (0 .. i - 1)
            for (var upper = 0; upper < i; upper++)
            {
                var backfillItem = _adapters[upper].GetItem(key);
                backfillItem.Set(item.Get());

                if (item is CacheItem concreteHit)
                {
                    backfillItem.ExpiresAt(concreteHit.Expiry);
                    if (backfillItem is CacheItem concreteUpper)
                    {
                        concreteUpper.Metadata = concreteHit.Metadata;
                    }
                }
                else if (DefaultLifetime.HasValue)
                {
                    backfillItem.ExpiresAfter(DefaultLifetime.Value);
                }

                var tags = item.GetTags();
                if (tags.Count > 0)
                {
                    backfillItem.Tag(tags);
                }

                _adapters[upper].Save(backfillItem);
            }

            return NormalizeItem(item);
        }

        return CacheItem.CreateMiss(key, TimeProvider);
    }

    protected override bool DoHasItem(string key)
    {
        foreach (var adapter in _adapters)
        {
            if (adapter.HasItem(key))
            {
                return true;
            }
        }

        return false;
    }

    protected override bool DoClear()
    {
        var allSucceeded = true;
        foreach (var adapter in _adapters)
        {
            if (!adapter.Clear())
            {
                allSucceeded = false;
            }
        }

        return allSucceeded;
    }

    protected override bool DoDeleteItem(string key)
    {
        var allSucceeded = true;
        foreach (var adapter in _adapters)
        {
            if (!adapter.DeleteItem(key))
            {
                allSucceeded = false;
            }
        }

        return allSucceeded;
    }

    protected override bool DoDeleteItems(IReadOnlyList<string> keys)
    {
        var allSucceeded = true;
        foreach (var adapter in _adapters)
        {
            if (!adapter.DeleteItems(keys))
            {
                allSucceeded = false;
            }
        }

        return allSucceeded;
    }

    protected override bool DoSave(CacheItem item)
    {
        var allSucceeded = true;
        foreach (var adapter in _adapters)
        {
            var target = adapter.GetItem(item.Key);
            target.Set(item.RawValue);

            if (item.HasExplicitExpiry)
            {
                target.ExpiresAt(item.Expiry);
            }
            else if (DefaultLifetime.HasValue)
            {
                target.ExpiresAfter(DefaultLifetime.Value);
            }

            if (item.PendingTags.Count > 0)
            {
                target.Tag(item.PendingTags);
            }

            if (target is CacheItem concreteTarget)
            {
                concreteTarget.Metadata = item.Metadata;
            }

            if (!adapter.Save(target))
            {
                allSucceeded = false;
            }
        }

        return allSucceeded;
    }

    private CacheItem NormalizeItem(ICacheItem item)
    {
        if (item is CacheItem concrete)
        {
            return concrete;
        }

        return CacheItem.CreateHit(item.Key, item.Get(), timeProvider: TimeProvider);
    }
}
