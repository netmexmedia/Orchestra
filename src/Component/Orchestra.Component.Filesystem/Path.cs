using System.Collections.Concurrent;
using Orchestra.Component.Filesystem.Exception;

namespace Orchestra.Component.Filesystem;

public static class Path
{
    private const int MaxCacheSize = 1024;
    private static readonly ConcurrentDictionary<string, string> CanonicalizeCache = new(StringComparer.Ordinal);

    public static string Canonicalize(string path)
    {
        ArgumentNullException.ThrowIfNull(path);

        if (path.Length == 0)
        {
            return string.Empty;
        }

        if (CanonicalizeCache.TryGetValue(path, out var cached))
        {
            return cached;
        }

        var working = path;

        // Expand leading '~' or '~/...' / '~\...'
        if (working[0] == '~' && (working.Length == 1 || working[1] is '/' or '\\'))
        {
            var home = GetHomeDirectory();
            working = working.Length == 1 ? home : home + working[1..];
        }

        working = Normalize(working);

        var (root, pathWithoutRoot) = Split(working);
        var parts = pathWithoutRoot.Split('/', StringSplitOptions.RemoveEmptyEntries);
        var canonicalParts = new List<string>(parts.Length);

        foreach (var part in parts)
        {
            if (part == ".")
            {
                continue;
            }

            if (part == "..")
            {
                if (canonicalParts.Count > 0 && canonicalParts[^1] != "..")
                {
                    canonicalParts.RemoveAt(canonicalParts.Count - 1);
                }
                else if (root.Length == 0)
                {
                    canonicalParts.Add("..");
                }

                continue;
            }

            canonicalParts.Add(part);
        }

        var result = root + string.Join('/', canonicalParts);

        if (CanonicalizeCache.Count >= MaxCacheSize)
        {
            CanonicalizeCache.Clear();
        }

        CanonicalizeCache[path] = result;
        return result;
    }

    public static string Normalize(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        return path.Replace('\\', '/');
    }

    public static string GetDirectory(string path)
    {
        ArgumentNullException.ThrowIfNull(path);

        if (path.Length == 0)
        {
            return string.Empty;
        }

        var canonical = Canonicalize(path);
        var (root, pathWithoutRoot) = Split(canonical);

        if (pathWithoutRoot.Length == 0)
        {
            return root;
        }

        var lastSlash = pathWithoutRoot.LastIndexOf('/');
        if (lastSlash < 0)
        {
            return root;
        }

        return root + pathWithoutRoot[..lastSlash];
    }

    public static string GetRoot(string path)
    {
        ArgumentNullException.ThrowIfNull(path);

        if (path.Length == 0)
        {
            return string.Empty;
        }

        var normalized = Normalize(path);
        var (root, _) = Split(normalized);
        return root;
    }

    public static string GetFilename(string path)
    {
        ArgumentNullException.ThrowIfNull(path);

        if (path.Length == 0)
        {
            return string.Empty;
        }

        var normalized = Normalize(path).TrimEnd('/');
        var (_, pathWithoutRoot) = Split(normalized);

        if (pathWithoutRoot.Length == 0)
        {
            return string.Empty;
        }

        var lastSlash = pathWithoutRoot.LastIndexOf('/');
        return lastSlash < 0 ? pathWithoutRoot : pathWithoutRoot[(lastSlash + 1)..];
    }

    public static string GetFilenameWithoutExtension(string path, string? extension = null)
    {
        var filename = GetFilename(path);
        if (filename.Length == 0)
        {
            return string.Empty;
        }

        if (extension is not null)
        {
            var normalizedExt = extension.StartsWith('.') ? extension : "." + extension;
            if (filename.EndsWith(normalizedExt, StringComparison.OrdinalIgnoreCase) && filename.Length > normalizedExt.Length)
            {
                return filename[..^normalizedExt.Length];
            }

            return filename;
        }

        var lastDot = filename.LastIndexOf('.');
        return lastDot <= 0 ? filename : filename[..lastDot];
    }

    public static string GetExtension(string path, bool forceLowerCase = false)
    {
        var filename = GetFilename(path);
        if (filename.Length == 0)
        {
            return string.Empty;
        }

        var lastDot = filename.LastIndexOf('.');
        if (lastDot <= 0 || lastDot == filename.Length - 1)
        {
            return string.Empty;
        }

        var ext = filename[(lastDot + 1)..];
        return forceLowerCase ? ext.ToLowerInvariant() : ext;
    }

    public static bool HasExtension(string path, string? extension = null, bool ignoreCase = false)
    {
        var actualExt = GetExtension(path);
        if (extension is null)
        {
            return actualExt.Length > 0;
        }

        var expected = extension.TrimStart('.');
        var comparison = ignoreCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        return string.Equals(actualExt, expected, comparison);
    }

    public static bool HasExtension(string path, IEnumerable<string> extensions, bool ignoreCase = false)
    {
        ArgumentNullException.ThrowIfNull(extensions);

        var actualExt = GetExtension(path);
        var comparison = ignoreCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

        foreach (var ext in extensions)
        {
            var expected = ext.TrimStart('.');
            if (string.Equals(actualExt, expected, comparison))
            {
                return true;
            }
        }

        return false;
    }

    public static string ChangeExtension(string path, string extension)
    {
        ArgumentNullException.ThrowIfNull(path);
        ArgumentNullException.ThrowIfNull(extension);

        if (path.Length == 0)
        {
            return string.Empty;
        }

        var normalized = Normalize(path);
        var filename = GetFilename(normalized);
        if (filename.Length == 0)
        {
            return normalized;
        }

        var formattedExt = extension.Length == 0
            ? string.Empty
            : (extension.StartsWith('.') ? extension : "." + extension);

        var lastSlash = normalized.LastIndexOf('/');
        var prefix = lastSlash >= 0 ? normalized[..(lastSlash + 1)] : string.Empty;
        var lastDot = filename.LastIndexOf('.');

        if (lastDot <= 0)
        {
            return prefix + filename + formattedExt;
        }

        return prefix + filename[..lastDot] + formattedExt;
    }

    public static bool IsAbsolute(string path)
    {
        ArgumentNullException.ThrowIfNull(path);

        if (path.Length == 0)
        {
            return false;
        }

        if (path[0] == '~' && (path.Length == 1 || path[1] is '/' or '\\'))
        {
            return true;
        }

        var normalized = Normalize(path);
        var (root, _) = Split(normalized);
        return root.Length > 0;
    }

    public static bool IsRelative(string path) => !IsAbsolute(path);

    public static string MakeAbsolute(string path, string basePath)
    {
        ArgumentNullException.ThrowIfNull(path);
        ArgumentNullException.ThrowIfNull(basePath);

        if (basePath.Length == 0)
        {
            throw new InvalidArgumentException("The base path must be a non-empty string.", nameof(basePath));
        }

        if (!IsAbsolute(basePath))
        {
            throw new InvalidArgumentException($"The base path \"{basePath}\" is not an absolute path.", nameof(basePath));
        }

        if (IsAbsolute(path))
        {
            return Canonicalize(path);
        }

        if (path.Length == 0)
        {
            return Canonicalize(basePath);
        }

        var schemeIndex = basePath.IndexOf("://", StringComparison.Ordinal);
        if (schemeIndex >= 0)
        {
            var schemePrefix = basePath[..(schemeIndex + 3)];
            var remainder = basePath[(schemeIndex + 3)..];
            return schemePrefix + Canonicalize(remainder.TrimEnd('/') + "/" + path);
        }

        return Canonicalize(basePath.TrimEnd('/', '\\') + "/" + path);
    }

    public static string MakeRelative(string path, string basePath)
    {
        ArgumentNullException.ThrowIfNull(path);
        ArgumentNullException.ThrowIfNull(basePath);

        var canonicalPath = Canonicalize(path);
        var canonicalBase = Canonicalize(basePath);

        var (pathRoot, relativePath) = Split(canonicalPath);
        var (baseRoot, relativeBase) = Split(canonicalBase);

        if (!RootsEqual(pathRoot, baseRoot))
        {
            throw new InvalidArgumentException(
                $"The path \"{path}\" cannot be made relative to \"{basePath}\", because they have different roots (\"{pathRoot}\" and \"{baseRoot}\").",
                nameof(path));
        }

        if (relativeBase.Length == 0)
        {
            return relativePath;
        }

        var pathParts = relativePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
        var baseParts = relativeBase.Split('/', StringSplitOptions.RemoveEmptyEntries);

        var commonCount = 0;
        var minLength = Math.Min(pathParts.Length, baseParts.Length);
        var comparison = IsCaseInsensitiveRoot(pathRoot) ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

        while (commonCount < minLength && string.Equals(pathParts[commonCount], baseParts[commonCount], comparison))
        {
            commonCount++;
        }

        var resultParts = new List<string>();
        for (var i = commonCount; i < baseParts.Length; i++)
        {
            resultParts.Add("..");
        }

        for (var i = commonCount; i < pathParts.Length; i++)
        {
            resultParts.Add(pathParts[i]);
        }

        return string.Join('/', resultParts);
    }

    public static bool IsBasePath(string basePath, string path)
    {
        ArgumentNullException.ThrowIfNull(basePath);
        ArgumentNullException.ThrowIfNull(path);

        var canonicalBase = Canonicalize(basePath);
        var canonicalPath = Canonicalize(path);

        var (baseRoot, _) = Split(canonicalBase);
        var comparison = IsCaseInsensitiveRoot(baseRoot) ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

        if (string.Equals(canonicalBase, canonicalPath, comparison))
        {
            return true;
        }

        var prefix = canonicalBase.EndsWith('/') ? canonicalBase : canonicalBase + "/";
        return canonicalPath.StartsWith(prefix, comparison);
    }

    public static string Join(params string[] paths)
    {
        ArgumentNullException.ThrowIfNull(paths);
        return Join((IEnumerable<string>)paths);
    }

    public static string Join(IEnumerable<string> paths)
    {
        ArgumentNullException.ThrowIfNull(paths);

        string? finalPath = null;
        var wasScheme = false;

        foreach (var path in paths)
        {
            if (string.IsNullOrEmpty(path))
            {
                continue;
            }

            if (finalPath is null)
            {
                finalPath = path;
                wasScheme = path.EndsWith("://", StringComparison.Ordinal);
                continue;
            }

            if (wasScheme)
            {
                finalPath += path.TrimStart('/', '\\');
                wasScheme = false;
            }
            else
            {
                finalPath = $"{finalPath.TrimEnd('/', '\\')}/{path.TrimStart('/', '\\')}";
            }
        }

        return finalPath is null ? string.Empty : Canonicalize(finalPath);
    }

    public static string? GetLongestCommonBasePath(params string[] paths)
    {
        ArgumentNullException.ThrowIfNull(paths);
        return GetLongestCommonBasePath((IEnumerable<string>)paths);
    }

    public static string? GetLongestCommonBasePath(IEnumerable<string> paths)
    {
        ArgumentNullException.ThrowIfNull(paths);

        var canonicalPaths = new List<string>();
        foreach (var p in paths)
        {
            ArgumentNullException.ThrowIfNull(p);
            canonicalPaths.Add(Canonicalize(p));
        }

        if (canonicalPaths.Count == 0)
        {
            return null;
        }

        var (firstRoot, firstRel) = Split(canonicalPaths[0]);
        var commonParts = firstRel.Split('/', StringSplitOptions.RemoveEmptyEntries).ToList();
        var comparison = IsCaseInsensitiveRoot(firstRoot) ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

        for (var i = 1; i < canonicalPaths.Count; i++)
        {
            var (root, rel) = Split(canonicalPaths[i]);
            if (!RootsEqual(firstRoot, root))
            {
                return null;
            }

            var parts = rel.Split('/', StringSplitOptions.RemoveEmptyEntries);
            var limit = Math.Min(commonParts.Count, parts.Length);
            var matchCount = 0;

            while (matchCount < limit && string.Equals(commonParts[matchCount], parts[matchCount], comparison))
            {
                matchCount++;
            }

            if (matchCount < commonParts.Count)
            {
                commonParts.RemoveRange(matchCount, commonParts.Count - matchCount);
            }
        }

        if (commonParts.Count == 0)
        {
            return firstRoot.Length > 0 ? firstRoot : null;
        }

        return firstRoot + string.Join('/', commonParts);
    }

    public static string GetHomeDirectory()
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (string.IsNullOrEmpty(home))
        {
            home = Environment.GetEnvironmentVariable("HOME")
                ?? Environment.GetEnvironmentVariable("USERPROFILE");
        }

        if (string.IsNullOrEmpty(home))
        {
            throw new RuntimeException("Cannot determine the home directory. Ensure the USERPROFILE or HOME environment variable is set.");
        }

        return Normalize(home).TrimEnd('/');
    }

    internal static (string Root, string PathWithoutRoot) Split(string normalizedPath)
    {
        if (normalizedPath.Length == 0)
        {
            return (string.Empty, string.Empty);
        }

        // Stream wrapper / URI scheme: e.g., "vfs://foo/bar" -> ("vfs://", "foo/bar")
        var schemeEnd = normalizedPath.IndexOf("://", StringComparison.Ordinal);
        if (schemeEnd > 0 && IsValidScheme(normalizedPath.AsSpan(0, schemeEnd)))
        {
            var root = normalizedPath[..(schemeEnd + 3)];
            return (root, normalizedPath[(schemeEnd + 3)..]);
        }

        // UNC path: "//server/share/dir" -> ("//server/share/", "dir")
        if (normalizedPath.StartsWith("//", StringComparison.Ordinal))
        {
            var serverEnd = normalizedPath.IndexOf('/', 2);
            if (serverEnd > 2)
            {
                var shareEnd = normalizedPath.IndexOf('/', serverEnd + 1);
                if (shareEnd > serverEnd + 1)
                {
                    return (normalizedPath[..(shareEnd + 1)], normalizedPath[(shareEnd + 1)..]);
                }

                return (normalizedPath + "/", string.Empty);
            }

            return ("//", normalizedPath[2..]);
        }

        // Windows drive letter: "C:/foo" or "C:" -> ("C:/", "foo")
        if (normalizedPath.Length >= 2 && char.IsAsciiLetter(normalizedPath[0]) && normalizedPath[1] == ':')
        {
            var driveRoot = char.ToUpperInvariant(normalizedPath[0]) + ":/";
            if (normalizedPath.Length == 2)
            {
                return (driveRoot, string.Empty);
            }

            if (normalizedPath[2] == '/')
            {
                return (driveRoot, normalizedPath[3..]);
            }

            // Drive-relative like "C:foo" -> treat as drive root + foo
            return (driveRoot, normalizedPath[2..]);
        }

        // POSIX root: "/foo" -> ("/", "foo")
        if (normalizedPath[0] == '/')
        {
            return ("/", normalizedPath[1..]);
        }

        return (string.Empty, normalizedPath);
    }

    private static bool IsValidScheme(ReadOnlySpan<char> scheme)
    {
        if (scheme.Length == 0 || !char.IsAsciiLetter(scheme[0]))
        {
            return false;
        }

        for (var i = 1; i < scheme.Length; i++)
        {
            var c = scheme[i];
            if (!char.IsAsciiLetterOrDigit(c) && c is not ('+' or '-' or '.'))
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsCaseInsensitiveRoot(string root)
        => OperatingSystem.IsWindows() || (root.Length >= 2 && char.IsAsciiLetter(root[0]) && root[1] == ':');

    private static bool RootsEqual(string a, string b)
    {
        var comparison = (IsCaseInsensitiveRoot(a) || IsCaseInsensitiveRoot(b))
            ? StringComparison.OrdinalIgnoreCase
            : StringComparison.Ordinal;
        return string.Equals(a, b, comparison);
    }
}
