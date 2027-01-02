namespace Orchestra.Component.Cache.Adapter;

public sealed class NullAdapter : AbstractAdapter
{
    public NullAdapter(TimeProvider? timeProvider = null)
        : base(defaultLifetime: null, timeProvider: timeProvider)
    {
    }

    protected override CacheItem DoGetItem(string key) => CacheItem.CreateMiss(key, TimeProvider);

    protected override bool DoHasItem(string key) => false;

    protected override bool DoClear() => true;

    protected override bool DoDeleteItem(string key) => true;

    protected override bool DoSave(CacheItem item) => true;
}