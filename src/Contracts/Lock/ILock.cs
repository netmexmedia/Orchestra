namespace Orchestra.Contracts.Lock;

public interface ILock : IAsyncDisposable
{
    string Resource { get; }
    bool IsAcquired { get; }
    Task<bool> AcquireAsync(CancellationToken cancellationToken = default);
    Task ReleaseAsync(CancellationToken cancellationToken = default);
}