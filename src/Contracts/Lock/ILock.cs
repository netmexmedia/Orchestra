namespace Orchestra.Contracts.Lock;

public interface ILock : IAsyncDisposable
{
    string Resource { get; }

    bool IsAcquired { get; }

    TimeSpan? RemainingLifetime { get; }

    Task<bool> AcquireAsync(CancellationToken cancellationToken = default)
        => AcquireAsync(blocking: false, cancellationToken);

    Task<bool> AcquireAsync(bool blocking, CancellationToken cancellationToken = default);

    Task RefreshAsync(TimeSpan? ttl = null, CancellationToken cancellationToken = default);

    Task ReleaseAsync(CancellationToken cancellationToken = default);
}
