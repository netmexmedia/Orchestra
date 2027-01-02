using System.Text.RegularExpressions;
using Orchestra.Contracts.AssetMapper;

namespace Orchestra.Component.AssetMapper.Compiler;

public sealed partial class JavaScriptImportCompiler : IAssetCompiler
{
    [GeneratedRegex(
        @"(?<prefix>\b(?:import|export)\s+(?:[^'""]+?\s+from\s+)?|\bimport\s*\(\s*)(?<quote>['""])(?<specifier>\.\.?/[^'""]+?)\k<quote>",
        RegexOptions.CultureInvariant,
        1000)]
    private static partial Regex RelativeImportRegex();

    public bool Supports(MappedAsset asset) =>
        asset.LogicalPath.EndsWith(".js", StringComparison.OrdinalIgnoreCase)
        || asset.LogicalPath.EndsWith(".mjs", StringComparison.OrdinalIgnoreCase);

    public string Compile(string content, MappedAsset asset, IAssetMapper assetMapper)
    {
        if (string.IsNullOrEmpty(content))
            return content;

        return RelativeImportRegex().Replace(content, match =>
        {
            var prefix = match.Groups["prefix"].Value;
            var quote = match.Groups["quote"].Value;
            var specifier = match.Groups["specifier"].Value;

            var (cleanRef, suffix) = AssetReferenceHelper.SplitQueryAndFragment(specifier);
            var targetLogicalPath = AssetReferenceHelper.ResolveRelativeLogicalPath(asset.LogicalPath, cleanRef);

            if (assetMapper.ResolvePhysicalFile(targetLogicalPath) is null)
                return match.Value;

            var publicPath = assetMapper.GetPublicPath(targetLogicalPath);
            return $"{prefix}{quote}{publicPath}{suffix}{quote}";
        });
    }

    public static IReadOnlyList<string> ExtractResolvedImports(string rawContent, string ownerLogicalPath, IAssetMapper assetMapper)
    {
        if (string.IsNullOrEmpty(rawContent))
            return [];

        var imports = new List<string>();
        foreach (Match match in RelativeImportRegex().Matches(rawContent))
        {
            var specifier = match.Groups["specifier"].Value;
            var (cleanRef, _) = AssetReferenceHelper.SplitQueryAndFragment(specifier);
            var targetLogicalPath = AssetReferenceHelper.ResolveRelativeLogicalPath(ownerLogicalPath, cleanRef);

            if (assetMapper.ResolvePhysicalFile(targetLogicalPath) is null)
                continue;

            var publicPath = assetMapper.GetPublicPath(targetLogicalPath);
            if (!imports.Contains(publicPath, StringComparer.Ordinal))
                imports.Add(publicPath);
        }

        return imports;
    }
}
