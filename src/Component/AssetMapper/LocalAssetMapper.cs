using System.Collections.Concurrent;
using System.Security.Cryptography;
using Orchestra.Contracts.AssetMapper;

namespace Orchestra.Component.AssetMapper;

public class LocalAssetMapper(string assetsDirectory) : IAssetMapper
{
    private readonly ConcurrentDictionary<string, string> _digestCache = new(StringComparer.OrdinalIgnoreCase);

    public string GetPublicPath(string logicalPath)
    {
        var clean = logicalPath.TrimStart('/');
        var fullPath = Path.Combine(assetsDirectory, clean.Replace('/', Path.DirectorySeparatorChar));
        if (!File.Exists(fullPath))
            return $"/assets/{clean}";

        var hash = _digestCache.GetOrAdd(clean, _ =>
        {
            var bytes = File.ReadAllBytes(fullPath);
            return Convert.ToHexString(SHA256.HashData(bytes))[..8].ToLowerInvariant();
        });

        var ext = Path.GetExtension(clean);
        var withoutExt = clean[..^ext.Length];
        return $"/assets/{withoutExt}-{hash}{ext}";
    }

    public string? ResolvePhysicalFile(string requestedPath)
    {
        var clean = requestedPath.TrimStart('/');
        var ext = Path.GetExtension(clean);
        var withoutExt = clean[..^ext.Length];

        // Strip "-<8-hex-digest>" suffix if present
        var dashIdx = withoutExt.LastIndexOf('-');
        var logicalBase = dashIdx > 0 && withoutExt.Length - dashIdx - 1 == 8
            ? withoutExt[..dashIdx]
            : withoutExt;

        var candidate = Path.Combine(assetsDirectory, $"{logicalBase}{ext}".Replace('/', Path.DirectorySeparatorChar));
        return File.Exists(candidate) ? candidate : null;
    }
}
