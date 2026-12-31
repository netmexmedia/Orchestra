using System.Text.RegularExpressions;
using Orchestra.Contracts.AssetMapper;

namespace Orchestra.Component.AssetMapper.Compiler;

public sealed partial class SourceMappingUrlCompiler : IAssetCompiler
{
    [GeneratedRegex(@"(?<prefix>//[#@]\s*sourceMappingURL=|/\*[#@]\s*sourceMappingURL=)(?<url>[^\s*]+)(?<suffix>\s*\*/)?", RegexOptions.CultureInvariant, 1000)]
    private static partial Regex SourceMapRegex();

    public bool Supports(MappedAsset asset) =>
        asset.LogicalPath.EndsWith(".js", StringComparison.OrdinalIgnoreCase)
        || asset.LogicalPath.EndsWith(".mjs", StringComparison.OrdinalIgnoreCase)
        || asset.LogicalPath.EndsWith(".css", StringComparison.OrdinalIgnoreCase);

    public string Compile(string content, MappedAsset asset, IAssetMapper assetMapper)
    {
        if (string.IsNullOrEmpty(content))
            return content;

        return SourceMapRegex().Replace(content, match =>
        {
            var rawUrl = match.Groups["url"].Value.Trim();
            if (AssetReferenceHelper.IsExternalOrFragment(rawUrl))
                return match.Value;

            var (cleanRef, suffix) = AssetReferenceHelper.SplitQueryAndFragment(rawUrl);
            var targetLogical = AssetReferenceHelper.ResolveRelativeLogicalPath(asset.LogicalPath, cleanRef);
            if (assetMapper.ResolvePhysicalFile(targetLogical) is null)
                return match.Value;

            var publicPath = assetMapper.GetPublicPath(targetLogical);
            return $"{match.Groups["prefix"].Value}{publicPath}{suffix}{match.Groups["suffix"].Value}";
        });
    }
}