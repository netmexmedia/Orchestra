using System.Collections.Concurrent;
using System.Security.Cryptography;
using Orchestra.Contracts.AssetMapper;

namespace Orchestra.Component.AssetMapper;

public class LocalAssetMapper(string assetsDirectory) : IAssetMapper
{
    private readonly ConcurrentDictionary<string, string> _digestCache = new(StringComparer.OrdinalIgnoreCase);

    public void ClearCache() => _digestCache.Clear();

    public string GetPublicPath(string logicalPath)
    {
        var clean = logicalPath.TrimStart('/');
        var fullPath = ResolveSafePath(clean);
        if (fullPath is null || !File.Exists(fullPath))
            return $"{AssetMapperConstants.PublicPrefix}{clean}";

        var hash = _digestCache.GetOrAdd(clean, _ =>
        {
            var bytes = File.ReadAllBytes(fullPath);
            return Convert.ToHexStringLower(SHA256.HashData(bytes))[..AssetMapperConstants.DigestLength];
        });

        var ext = Path.GetExtension(clean);
        var withoutExt = clean[..^ext.Length];
        return $"{AssetMapperConstants.PublicPrefix}{withoutExt}-{hash}{ext}";
    }

    public string? ResolvePhysicalFile(string requestedPath)
    {
        var clean = requestedPath.TrimStart('/');
        var ext = Path.GetExtension(clean);
        var withoutExt = clean[..^ext.Length];

        var dashIdx = withoutExt.LastIndexOf('-');
        var hasDigestSuffix = dashIdx > 0
                              && withoutExt.Length - dashIdx - 1 == AssetMapperConstants.DigestLength
                              && withoutExt[(dashIdx + 1)..].All(char.IsAsciiHexDigit);

        var logicalBase = hasDigestSuffix
            ? withoutExt[..dashIdx]
            : withoutExt;

        var candidate = ResolveSafePath($"{logicalBase}{ext}");
        return candidate is not null && File.Exists(candidate) ? candidate : null;
    }

    private string? ResolveSafePath(string relativePath)
    {
        var rootFullPath = Path.GetFullPath(assetsDirectory);
        if (!rootFullPath.EndsWith(Path.DirectorySeparatorChar))
            rootFullPath += Path.DirectorySeparatorChar;

        var candidateFullPath = Path.GetFullPath(
            Path.Combine(rootFullPath, relativePath.Replace('/', Path.DirectorySeparatorChar)));

        return candidateFullPath.StartsWith(rootFullPath, StringComparison.OrdinalIgnoreCase)
            ? candidateFullPath
            : null;
    }
}
