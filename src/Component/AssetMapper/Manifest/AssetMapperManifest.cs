using System.Text.Json;
using System.Text.Json.Serialization;
using Orchestra.Contracts.AssetMapper;

namespace Orchestra.Component.AssetMapper.Manifest;

public sealed class AssetMapperManifest
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true
    };

    private readonly Dictionary<string, ManifestEntry> _byLogicalPath;
    private readonly Dictionary<string, ManifestEntry> _byPublicPath;

    public AssetMapperManifest(IEnumerable<MappedAsset> assets)
    {
        _byLogicalPath = new Dictionary<string, ManifestEntry>(StringComparer.Ordinal);
        _byPublicPath = new Dictionary<string, ManifestEntry>(StringComparer.Ordinal);

        foreach (var asset in assets)
        {
            var entry = new ManifestEntry(asset.LogicalPath, asset.PublicPath, asset.Digest, asset.IsVendor);
            _byLogicalPath[asset.LogicalPath] = entry;
            _byPublicPath[AssetMapperRepository.NormalizeLogicalPath(asset.PublicPath)] = entry;
        }
    }

    public string? GetPublicPath(string logicalPath)
    {
        var clean = AssetMapperRepository.NormalizeLogicalPath(logicalPath);
        return _byLogicalPath.TryGetValue(clean, out var entry) ? entry.PublicPath : null;
    }

    public string? GetLogicalPathFromPublicPath(string publicPath)
    {
        var clean = AssetMapperRepository.NormalizeLogicalPath(publicPath);
        return _byPublicPath.TryGetValue(clean, out var entry) ? entry.LogicalPath : null;
    }

    public IReadOnlyDictionary<string, string> ToPublicPathMap() =>
        _byLogicalPath.ToDictionary(kv => kv.Key, kv => kv.Value.PublicPath, StringComparer.Ordinal);

    public string ToJson()
    {
        var map = _byLogicalPath.ToDictionary(
            kv => kv.Key,
            kv => new SerializedEntry(kv.Value.PublicPath, kv.Value.Digest, kv.Value.IsVendor),
            StringComparer.Ordinal);
        return JsonSerializer.Serialize(map, SerializerOptions);
    }

    public static AssetMapperManifest FromJson(string json)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(json);

        var parsed = JsonSerializer.Deserialize<Dictionary<string, SerializedEntry>>(json, SerializerOptions)
                     ?? new Dictionary<string, SerializedEntry>(StringComparer.Ordinal);

        var assets = parsed.Select(kv => new MappedAsset(
            LogicalPath: kv.Key,
            SourcePath: string.Empty,
            PublicPath: kv.Value.PublicPath,
            Digest: kv.Value.Digest,
            IsVendor: kv.Value.IsVendor));

        return new AssetMapperManifest(assets);
    }

    private sealed record ManifestEntry(string LogicalPath, string PublicPath, string Digest, bool IsVendor);

    private sealed record SerializedEntry(
        [property: JsonPropertyName("publicPath")] string PublicPath,
        [property: JsonPropertyName("digest")] string Digest,
        [property: JsonPropertyName("isVendor")] bool IsVendor);
}
