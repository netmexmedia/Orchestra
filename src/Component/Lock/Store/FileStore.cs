using System.Security.Cryptography;
using System.Text;
using Orchestra.Contracts.Lock.Exception;

namespace Orchestra.Component.Lock.Store;

public sealed class FileStore : IBlockingStore
{
    private sealed record HandleState(FileStream Stream, string FilePath);

    private readonly string _stateKey = $"{nameof(FileStore)}_{Guid.NewGuid():N}";
    private readonly string _lockDirectory;
    private readonly TimeSpan _retryDelay;

    public FileStore(string? lockDirectory = null, TimeSpan? retryDelay = null)
    {
        _lockDirectory = string.IsNullOrWhiteSpace(lockDirectory)
            ? Path.Combine(Path.GetTempPath(), "orchestra-locks")
            : lockDirectory;

        _retryDelay = retryDelay ?? TimeSpan.FromMilliseconds(25);
        if (_retryDelay <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(retryDelay), "Retry delay must be greater than TimeSpan.Zero.");
        }

        Directory.CreateDirectory(_lockDirectory);
    }

    public Task SaveAsync(Key key, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(key);
        cancellationToken.ThrowIfCancellationRequested();

        if (key.HasState(_stateKey))
        {
            return Task.CompletedTask;
        }

        var path = GetLockFilePath(key.Resource);
        try
        {
            var stream = new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            key.SetState(_stateKey, new HandleState(stream, path));
            return Task.CompletedTask;
        }
        catch (IOException)
        {
            throw new LockConflictedException(key.Resource);
        }
        catch (UnauthorizedAccessException ex)
        {
            throw new LockAcquiringException(key.Resource, $"Access denied acquiring file lock at \"{path}\".", ex);
        }
    }

    public async Task WaitAndSaveAsync(Key key, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(key);

        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                await SaveAsync(key, cancellationToken).ConfigureAwait(false);
                return;
            }
            catch (LockConflictedException)
            {
                await Task.Delay(_retryDelay, cancellationToken).ConfigureAwait(false);
            }
        }
    }

    public Task PutOffExpirationAsync(Key key, TimeSpan ttl, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(key);
        cancellationToken.ThrowIfCancellationRequested();

        if (ttl <= TimeSpan.Zero)
        {
            throw new InvalidTtlException("Lock TTL must be greater than TimeSpan.Zero.");
        }

        if (!key.HasState(_stateKey))
        {
            throw new LockExpiredException(key.Resource);
        }

        key.ResetLifetime(ttl);
        return Task.CompletedTask;
    }

    public Task DeleteAsync(Key key, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(key);
        cancellationToken.ThrowIfCancellationRequested();

        if (!key.TryGetState<HandleState>(_stateKey, out var handle))
        {
            return Task.CompletedTask;
        }

        key.RemoveState(_stateKey);

        try
        {
            handle.Stream.Dispose();
        }
        catch (System.Exception ex)
        {
            throw new LockReleasingException(key.Resource, $"Failed to close file lock stream for \"{key.Resource}\".", ex);
        }

        try
        {
            if (File.Exists(handle.FilePath))
            {
                File.Delete(handle.FilePath);
            }
        }
        catch (IOException)
        {
            // Another process may have immediately acquired the lock file after stream disposal; ignore cleanup race.
        }

        return Task.CompletedTask;
    }

    public Task<bool> ExistsAsync(Key key, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(key);
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(key.HasState(_stateKey));
    }

    private string GetLockFilePath(string resource)
    {
        var hash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(resource)));
        var sanitized = new string([.. resource.Where(c => char.IsLetterOrDigit(c) || c is '-' or '_')]);
        if (sanitized.Length > 32)
        {
            sanitized = sanitized[..32];
        }

        var fileName = string.IsNullOrEmpty(sanitized)
            ? $"lock-{hash}.lock"
            : $"lock-{sanitized}-{hash[..16]}.lock";

        return Path.Combine(_lockDirectory, fileName);
    }
}
