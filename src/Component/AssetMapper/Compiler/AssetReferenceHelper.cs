namespace Orchestra.Component.AssetMapper.Compiler;

internal static class AssetReferenceHelper
{
    public static bool IsExternalOrFragment(string reference)
    {
        if (string.IsNullOrWhiteSpace(reference))
            return true;

        var trimmed = reference.Trim();
        return trimmed.StartsWith('#')
               || trimmed.StartsWith("//", StringComparison.Ordinal)
               || trimmed.StartsWith("data:", StringComparison.OrdinalIgnoreCase)
               || trimmed.StartsWith("blob:", StringComparison.OrdinalIgnoreCase)
               || trimmed.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
               || trimmed.StartsWith("https://", StringComparison.OrdinalIgnoreCase);
    }

    public static (string PathWithoutSuffix, string QueryAndFragment) SplitQueryAndFragment(string reference)
    {
        var qIdx = reference.IndexOf('?');
        var hIdx = reference.IndexOf('#');

        var splitIdx = (qIdx, hIdx) switch
        {
            ( < 0, < 0) => -1,
            ( >= 0, < 0) => qIdx,
            ( < 0, >= 0) => hIdx,
            _ => Math.Min(qIdx, hIdx)
        };

        return splitIdx < 0
            ? (reference, string.Empty)
            : (reference[..splitIdx], reference[splitIdx..]);
    }

    public static string ResolveRelativeLogicalPath(string currentLogicalPath, string relativeReference)
    {
        if (relativeReference.StartsWith('/'))
            return relativeReference.TrimStart('/');

        var dirIdx = currentLogicalPath.LastIndexOf('/');
        var baseDir = dirIdx >= 0 ? currentLogicalPath[..dirIdx] : string.Empty;

        var segments = new List<string>(
            baseDir.Length == 0 ? [] : baseDir.Split('/', StringSplitOptions.RemoveEmptyEntries));

        foreach (var part in relativeReference.Replace('\\', '/').Split('/', StringSplitOptions.RemoveEmptyEntries))
        {
            if (part == ".")
                continue;

            if (part == "..")
            {
                if (segments.Count > 0)
                    segments.RemoveAt(segments.Count - 1);
                continue;
            }

            segments.Add(part);
        }

        return string.Join('/', segments);
    }
}
