namespace Orchestra.Component.Cache;

public interface IPrunableCache
{
    bool Prune();

    Task<bool> PruneAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Prune());
    }
}