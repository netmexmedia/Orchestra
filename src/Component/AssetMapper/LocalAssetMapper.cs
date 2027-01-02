using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using Orchestra.Component.AssetMapper.Compiler;
using Orchestra.Component.AssetMapper.Exception;
using Orchestra.Component.AssetMapper.Manifest;
using Orchestra.Contracts.AssetMapper;
using Orchestra.Contracts.Service;

namespace Orchestra.Component.AssetMapper;

public class LocalAssetMapper : IAssetMapper, IResettable
{
    private static readonly AsyncLocal<HashSet<string>?> ActiveCompilationChain = new();

    private readonly AssetMapperRepository _repository;
    private readonly IAssetCompiler _compiler;
    private readonly AssetMapperManifest? _manifest;
    private readonly ConcurrentDictionary<string, CachedAssetRecord> _cache = new(StringComparer.Ordinal);

    public LocalAssetMapper(string assetsDirectory)
        : this(new AssetMapperRepository(assetsDirectory), new AssetCompiler(), manifest: null)
    {
    }

    public LocalAssetMapper(
        AssetMapperRepository repository,
        IAssetCompiler? compiler = null,
        AssetMapperManifest? manifest = null)
    {
        ArgumentNullException.ThrowIfNull(repository);
        _repository = repository;
        _compiler = compiler ?? new AssetCompiler();
        _manifest = manifest;
    }

    public void ClearCache()
    {
        _cache.Clear();
        _repository.Reset();
    }

    public void Reset() => ClearCache();

    public string GetPublicPath(string logicalPath)
    {
        if (string.IsNullOrWhiteSpace(logicalPath))
            return AssetMapperConstants.PublicPrefix;

        var clean = AssetMapperRepository.NormalizeLogicalPath(logicalPath);
        if (clean.Length == 0)
            return AssetMapperConstants.PublicPrefix;

        if (_manifest?.GetPublicPath(clean) is { } manifestPublicPath)
            return manifestPublicPath;

        var asset = GetAsset(clean);
        return asset is not null
            ? asset.PublicPath
            : $"{AssetMapperConstants.PublicPrefix}{clean}";
    }

    public string? ResolvePhysicalFile(string requestedPath)
    {
        if (string.IsNullOrWhiteSpace(requestedPath))
            return null;

        var clean = AssetMapperRepository.NormalizeLogicalPath(requestedPath);
        if (clean.Length == 0)
            return null;

        if (_manifest?.GetLogicalPathFromPublicPath(clean) is { } manifestLogical)
            return _repository.Find(manifestLogical);

        var directMatch = _repository.Find(clean);
        if (directMatch is not null)
            return directMatch;

        var ext = Path.GetExtension(clean);
        var withoutExt = clean[..^ext.Length];

        var dashIdx = withoutExt.LastIndexOf('-');
        var hasDigestSuffix = dashIdx > 0
                              && withoutExt.Length - dashIdx - 1 == AssetMapperConstants.DigestLength
                              && withoutExt[(dashIdx + 1)..].All(char.IsAsciiHexDigit);

        if (!hasDigestSuffix)
            return null;

        var logicalBase = withoutExt[..dashIdx];
        return _repository.Find($"{logicalBase}{ext}");
    }

    public MappedAsset? GetAsset(string logicalPath)
    {
        if (string.IsNullOrWhiteSpace(logicalPath))
            return null;

        var clean = AssetMapperRepository.NormalizeLogicalPath(logicalPath);
        if (clean.Length == 0)
            return null;

        var fullPath = _repository.Find(clean);
        if (fullPath is null || !File.Exists(fullPath))
            return null;

        var fileInfo = new FileInfo(fullPath);
        var stamp = new FileStamp(fileInfo.LastWriteTimeUtc.Ticks, fileInfo.Length);

        if (_cache.TryGetValue(clean, out var cached) && cached.Stamp == stamp)
            return cached.Asset;

        var built = BuildMappedAsset(clean, fullPath);
        _cache[clean] = new CachedAssetRecord(stamp, built);
        return built;
    }

    public MappedAsset? GetAssetFromPublicPath(string publicPath)
    {
        if (string.IsNullOrWhiteSpace(publicPath))
            return null;

        var clean = AssetMapperRepository.NormalizeLogicalPath(publicPath);
        if (clean.Length == 0)
            return null;

        if (_manifest?.GetLogicalPathFromPublicPath(clean) is { } manifestLogical)
            return GetAsset(manifestLogical);

        var sourcePath = ResolvePhysicalFile(clean);
        if (sourcePath is null)
            return null;

        var logical = _repository.FindLogicalPath(sourcePath);
        return logical is null ? null : GetAsset(logical);
    }

    public IEnumerable<MappedAsset> AllAssets()
    {
        foreach (var (logicalPath, _) in _repository.All())
        {
            var asset = GetAsset(logicalPath);
            if (asset is not null)
                yield return asset;
        }
    }

    public AssetMapperManifest CompileToDirectory(string outputDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(outputDirectory);
        Directory.CreateDirectory(outputDirectory);

        var assets = AllAssets().ToList();
        foreach (var asset in assets)
        {
            var relativePublic = AssetMapperRepository.NormalizeLogicalPath(asset.PublicPath);
            var targetFile = AssetMapperRepository.ResolveSafeChildPath(
                Path.GetFullPath(outputDirectory).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar,
                relativePublic);

            if (targetFile is null)
                continue;

            var targetDir = Path.GetDirectoryName(targetFile);
            if (!string.IsNullOrEmpty(targetDir))
                Directory.CreateDirectory(targetDir);

            if (asset.Content is not null)
                File.WriteAllText(targetFile, asset.Content, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            else
                File.Copy(asset.SourcePath, targetFile, overwrite: true);
        }

        var manifest = new AssetMapperManifest(assets);
        var manifestPath = Path.Combine(outputDirectory, AssetMapperConstants.DefaultManifestFileName);
        File.WriteAllText(manifestPath, manifest.ToJson(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        return manifest;
    }

    private MappedAsset BuildMappedAsset(string logicalPath, string sourcePath)
    {
        var chain = ActiveCompilationChain.Value;
        var createdChain = false;
        if (chain is null)
        {
            chain = new HashSet<string>(StringComparer.Ordinal);
            ActiveCompilationChain.Value = chain;
            createdChain = true;
        }

        if (!chain.Add(logicalPath))
        {
            var ordered = chain.Append(logicalPath).ToList();
            throw new CircularAssetReferenceException(ordered);
        }

        try
        {
            var isText = MimeTypeResolver.IsTextAsset(logicalPath);
            var isVendor = _repository.IsVendorPath(logicalPath);

            string? compiledContent = null;
            IReadOnlyList<string>? jsImports = null;
            byte[] bytesForHash;

            var draftAsset = new MappedAsset(
                LogicalPath: logicalPath,
                SourcePath: sourcePath,
                PublicPath: $"{AssetMapperConstants.PublicPrefix}{logicalPath}",
                Digest: string.Empty,
                IsVendor: isVendor);

            if (isText)
            {
                var rawText = File.ReadAllText(sourcePath, Encoding.UTF8);
                compiledContent = _compiler.Supports(draftAsset)
                    ? _compiler.Compile(rawText, draftAsset, this)
                    : rawText;

                if (logicalPath.EndsWith(".js", StringComparison.OrdinalIgnoreCase)
                    || logicalPath.EndsWith(".mjs", StringComparison.OrdinalIgnoreCase))
                {
                    jsImports = JavaScriptImportCompiler.ExtractResolvedImports(rawText, logicalPath, this);
                }

                bytesForHash = Encoding.UTF8.GetBytes(compiledContent);
            }
            else
            {
                bytesForHash = File.ReadAllBytes(sourcePath);
            }

            var digest = Convert.ToHexStringLower(SHA256.HashData(bytesForHash))[..AssetMapperConstants.DigestLength];
            var ext = Path.GetExtension(logicalPath);
            var withoutExt = logicalPath[..^ext.Length];
            var publicPath = $"{AssetMapperConstants.PublicPrefix}{withoutExt}-{digest}{ext}";

            return draftAsset with
            {
                PublicPath = publicPath,
                Digest = digest,
                Content = compiledContent,
                JavaScriptImports = jsImports
            };
        }
        finally
        {
            chain.Remove(logicalPath);
            if (createdChain)
                ActiveCompilationChain.Value = null;
        }
    }

    private readonly record struct FileStamp(long LastWriteTicks, long Length);
    private sealed record CachedAssetRecord(FileStamp Stamp, MappedAsset Asset);
}
