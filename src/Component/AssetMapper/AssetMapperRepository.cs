using Orchestra.Contracts.AssetMapper;
using Orchestra.Contracts.Service;

namespace Orchestra.Component.AssetMapper;

public sealed class AssetMapperRepository : IAssetMapperRepository, IResettable
{
    private static readonly StringComparison PathComparison = OperatingSystem.IsWindows()
        ? StringComparison.OrdinalIgnoreCase
        : StringComparison.Ordinal;

    private readonly Lock _lock = new();
    private readonly List<AssetRoot> _roots = [];
    private Dictionary<string, AssetEntry>? _cachedAssets;

    public AssetMapperRepository()
    {
    }

    public AssetMapperRepository(string assetsDirectory)
    {
        AddPath(assetsDirectory);
    }

    public void AddPath(string path, string? namespacePrefix = null, bool isVendor = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        var normalizedRoot = NormalizeDirectoryPath(path);
        var normalizedPrefix = NormalizeNamespacePrefix(namespacePrefix);

        lock (_lock)
        {
            _roots.Add(new AssetRoot(normalizedRoot, normalizedPrefix, isVendor));
            _cachedAssets = null;
        }
    }

    public string? Find(string logicalPath)
    {
        if (string.IsNullOrWhiteSpace(logicalPath))
            return null;

        var cleanLogical = NormalizeLogicalPath(logicalPath);
        if (cleanLogical.Length == 0)
            return null;

        List<AssetRoot> snapshot;
        lock (_lock)
        {
            snapshot = [.. _roots];
        }

        foreach (var root in snapshot)
        {
            string relativePart;
            if (root.NamespacePrefix.Length == 0)
            {
                relativePart = cleanLogical;
            }
            else if (cleanLogical.StartsWith(root.NamespacePrefix + "/", StringComparison.Ordinal))
            {
                relativePart = cleanLogical[(root.NamespacePrefix.Length + 1)..];
            }
            else
            {
                continue;
            }

            var candidate = ResolveSafeChildPath(root.DirectoryPath, relativePart);
            if (candidate is not null && File.Exists(candidate))
                return candidate;
        }

        return null;
    }

    public string? FindLogicalPath(string sourcePath)
    {
        if (string.IsNullOrWhiteSpace(sourcePath))
            return null;

        var fullSource = Path.GetFullPath(sourcePath);

        List<AssetRoot> snapshot;
        lock (_lock)
        {
            snapshot = [.. _roots];
        }

        foreach (var root in snapshot)
        {
            if (!fullSource.StartsWith(root.DirectoryPath, PathComparison))
                continue;

            var rel = fullSource[root.DirectoryPath.Length..].Replace('\\', '/');
            if (rel.Length == 0)
                continue;

            return root.NamespacePrefix.Length == 0
                ? rel
                : $"{root.NamespacePrefix}/{rel}";
        }

        return null;
    }

    public bool IsVendorPath(string logicalPath)
    {
        var clean = NormalizeLogicalPath(logicalPath);
        return GetOrBuildIndex().TryGetValue(clean, out var entry) && entry.IsVendor;
    }

    public IReadOnlyDictionary<string, string> All()
    {
        return GetOrBuildIndex().ToDictionary(kv => kv.Key, kv => kv.Value.SourcePath, StringComparer.Ordinal);
    }

    public void Reset()
    {
        lock (_lock)
        {
            _cachedAssets = null;
        }
    }

    private Dictionary<string, AssetEntry> GetOrBuildIndex()
    {
        lock (_lock)
        {
            if (_cachedAssets is not null)
                return _cachedAssets;

            var result = new Dictionary<string, AssetEntry>(StringComparer.Ordinal);
            foreach (var root in _roots)
            {
                if (!Directory.Exists(root.DirectoryPath))
                    continue;

                foreach (var file in Directory.EnumerateFiles(root.DirectoryPath, "*", SearchOption.AllDirectories))
                {
                    var fullFile = Path.GetFullPath(file);
                    var rel = fullFile[root.DirectoryPath.Length..].Replace('\\', '/');
                    if (rel.Length == 0)
                        continue;

                    var logical = root.NamespacePrefix.Length == 0
                        ? rel
                        : $"{root.NamespacePrefix}/{rel}";

                    result.TryAdd(logical, new AssetEntry(fullFile, root.IsVendor));
                }
            }

            _cachedAssets = result;
            return result;
        }
    }

    internal static string NormalizeLogicalPath(string path)
    {
        var normalized = path.Replace('\\', '/').Trim();
        if (normalized.StartsWith(AssetMapperConstants.PublicPrefix, StringComparison.Ordinal))
            normalized = normalized[AssetMapperConstants.PublicPrefix.Length..];

        return normalized.TrimStart('/');
    }

    internal static string? ResolveSafeChildPath(string rootDirectoryWithSeparator, string relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath))
            return null;

        var sanitized = relativePath.Replace('/', Path.DirectorySeparatorChar).Replace('\\', Path.DirectorySeparatorChar);
        if (Path.IsPathRooted(sanitized))
            return null;

        var candidate = Path.GetFullPath(Path.Combine(rootDirectoryWithSeparator, sanitized));
        return candidate.StartsWith(rootDirectoryWithSeparator, PathComparison) && candidate.Length > rootDirectoryWithSeparator.Length
            ? candidate
            : null;
    }

    private static string NormalizeDirectoryPath(string path)
    {
        var full = Path.GetFullPath(path);
        return full.EndsWith(Path.DirectorySeparatorChar)
            ? full
            : full + Path.DirectorySeparatorChar;
    }

    private static string NormalizeNamespacePrefix(string? prefix)
    {
        if (string.IsNullOrWhiteSpace(prefix))
            return string.Empty;

        return prefix.Replace('\\', '/').Trim('/');
    }

    private sealed record AssetRoot(string DirectoryPath, string NamespacePrefix, bool IsVendor);
    private sealed record AssetEntry(string SourcePath, bool IsVendor);
}
