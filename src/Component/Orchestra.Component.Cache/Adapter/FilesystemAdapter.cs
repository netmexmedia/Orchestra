using System.Security.Cryptography;
using System.Text;
using Orchestra.Component.Cache.Marshaller;
using Orchestra.Contracts.Cache.Exception;

namespace Orchestra.Component.Cache.Adapter;

public sealed class FilesystemAdapter : AbstractAdapter, IPrunableCache
{
    private readonly string _directory;
    private readonly ICacheMarshaller _marshaller;

    public FilesystemAdapter(
        string @namespace = "",
        TimeSpan? defaultLifetime = null,
        string? directory = null,
        TimeProvider? timeProvider = null,
        ICacheMarshaller? marshaller = null)
        : base(defaultLifetime, timeProvider)
    {
        CacheKeyValidator.ValidateNamespace(@namespace);

        var rootDir = string.IsNullOrWhiteSpace(directory)
            ? Path.Combine(Path.GetTempPath(), "orchestra-cache")
            : directory;

        _directory = string.IsNullOrEmpty(@namespace)
            ? rootDir
            : Path.Combine(rootDir, @namespace);

        _marshaller = marshaller ?? JsonCacheMarshaller.Default;
        Directory.CreateDirectory(_directory);
    }

    public string DirectoryPath => _directory;

    public bool Prune()
    {
        ThrowIfDisposed();

        if (!Directory.Exists(_directory))
        {
            return true;
        }

        var allSucceeded = true;
        foreach (var file in Directory.EnumerateFiles(_directory, "*.cache", SearchOption.AllDirectories))
        {
            try
            {
                var bytes = File.ReadAllBytes(file);
                var envelope = _marshaller.Unmarshall(bytes);
                if (IsExpired(envelope.Expiry))
                {
                    File.Delete(file);
                }
            }
            catch (FileNotFoundException)
            {
                // Removed concurrently
            }
            catch
            {
                allSucceeded = false;
            }
        }

        return allSucceeded;
    }

    protected override CacheItem DoGetItem(string key)
    {
        var path = GetFilePath(key);
        if (!File.Exists(path))
        {
            return CacheItem.CreateMiss(key, TimeProvider);
        }

        try
        {
            var payload = File.ReadAllBytes(path);
            var envelope = _marshaller.Unmarshall(payload);

            if (IsExpired(envelope.Expiry))
            {
                TryDeleteFile(path);
                return CacheItem.CreateMiss(key, TimeProvider);
            }

            var value = JsonCacheMarshaller.Unpack(envelope);
            return CacheItem.CreateHit(key, value, envelope.Expiry, envelope.Metadata, TimeProvider);
        }
        catch (FileNotFoundException)
        {
            return CacheItem.CreateMiss(key, TimeProvider);
        }
        catch (CacheException)
        {
            TryDeleteFile(path);
            return CacheItem.CreateMiss(key, TimeProvider);
        }
    }

    protected override bool DoHasItem(string key) => DoGetItem(key).IsHit;

    protected override bool DoClear()
    {
        if (!Directory.Exists(_directory))
        {
            return true;
        }

        var allSucceeded = true;
        foreach (var entry in Directory.EnumerateFileSystemEntries(_directory))
        {
            try
            {
                if (Directory.Exists(entry))
                {
                    Directory.Delete(entry, recursive: true);
                }
                else
                {
                    File.Delete(entry);
                }
            }
            catch
            {
                allSucceeded = false;
            }
        }

        return allSucceeded;
    }

    protected override bool DoDeleteItem(string key)
    {
        var path = GetFilePath(key);
        TryDeleteFile(path);
        return true;
    }

    protected override bool DoSave(CacheItem item)
    {
        if (IsExpired(item.Expiry))
        {
            DoDeleteItem(item.Key);
            return true;
        }

        var path = GetFilePath(item.Key);
        var parentDir = Path.GetDirectoryName(path)!;
        Directory.CreateDirectory(parentDir);

        var meta = new Dictionary<string, object?>(item.Metadata, StringComparer.Ordinal);
        if (item.PendingTags.Count > 0)
        {
            meta[CacheMetadataKeys.Tags] = item.PendingTags.ToArray();
        }

        var envelope = JsonCacheMarshaller.Pack(item.RawValue, item.Expiry, meta);
        var bytes = _marshaller.Marshall(envelope);

        var tempFile = Path.Combine(parentDir, $".tmp_{Guid.NewGuid():N}");
        try
        {
            File.WriteAllBytes(tempFile, bytes);
            File.Move(tempFile, path, overwrite: true);
            return true;
        }
        catch
        {
            TryDeleteFile(tempFile);
            return false;
        }
    }

    private string GetFilePath(string key)
    {
        var hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(key));
        var hex = Convert.ToHexStringLower(hashBytes);
        return Path.Combine(_directory, hex[..2], hex[2..4], $"{hex}.cache");
    }

    private static void TryDeleteFile(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch
        {
            // Best-effort cleanup
        }
    }
}
