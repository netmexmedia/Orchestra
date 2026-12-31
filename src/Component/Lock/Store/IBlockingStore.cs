namespace Orchestra.Component.Lock.Store;

public interface IBlockingStore : IPersistingStore
{
    Task WaitAndSaveAsync(Key key, CancellationToken cancellationToken = default);
}