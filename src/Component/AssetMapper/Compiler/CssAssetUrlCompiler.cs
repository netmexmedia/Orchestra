using System.Text.RegularExpressions;
using Orchestra.Contracts.AssetMapper;

namespace Orchestra.Component.AssetMapper.Compiler;

public sealed partial class CssAssetUrlCompiler : IAssetCompiler
{
    private static readonly TimeSpan RegexTimeout = TimeSpan.FromSeconds(1);

    [GeneratedRegex(@"url\(\s*(?<quote>['""]?)(?<path>[^)'""]+?)\k<quote>\s*\)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, 1000)]
    private static partial Regex UrlFunctionRegex();

    [GeneratedRegex(@"@import\s+(?<quote>['""])(?<path>[^'""]+?)\k<quote>", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, 1000)]
    private static partial Regex AtImportStringRegex();

    public bool Supports(MappedAsset asset) =>
        asset.LogicalPath.EndsWith(".css", StringComparison.OrdinalIgnoreCase);

    public string Compile(string content, MappedAsset asset, IAssetMapper assetMapper)
    {
        if (string.IsNullOrEmpty(content))
            return content;

        var pass1 = UrlFunctionRegex().Replace(content, match =>
        {
            var rawPath = match.Groups["path"].Value.Trim();
            var resolved = ResolveCssReference(rawPath, asset.LogicalPath, assetMapper);
            if (resolved is null)
                return match.Value;

            var quote = match.Groups["quote"].Value;
            return $"url({quote}{resolved}{quote})";
        });

        return AtImportStringRegex().Replace(pass1, match =>
        {
            var rawPath = match.Groups["path"].Value.Trim();
            var resolved = ResolveCssReference(rawPath, asset.LogicalPath, assetMapper);
            if (resolved is null)
                return match.Value;

            var quote = match.Groups["quote"].Value;
            return $"@import {quote}{resolved}{quote}";
        });
    }

    private static string? ResolveCssReference(string rawReference, string ownerLogicalPath, IAssetMapper assetMapper)
    {
        if (AssetReferenceHelper.IsExternalOrFragment(rawReference))
            return null;

        var (cleanRef, suffix) = AssetReferenceHelper.SplitQueryAndFragment(rawReference);
        if (string.IsNullOrWhiteSpace(cleanRef))
            return null;

        var targetLogicalPath = AssetReferenceHelper.ResolveRelativeLogicalPath(ownerLogicalPath, cleanRef);
        if (assetMapper.ResolvePhysicalFile(targetLogicalPath) is null)
            return null;

        var publicPath = assetMapper.GetPublicPath(targetLogicalPath);
        return $"{publicPath}{suffix}";
    }
}
