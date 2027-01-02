using System.Collections;
using System.Globalization;
using System.Text.RegularExpressions;
using Orchestra.Component.Finder.Comparator;

namespace Orchestra.Component.Finder;

public sealed class Finder : IEnumerable<SplFileInfo>
{
    [Flags]
    private enum Mode
    {
        None = 0,
        Files = 1,
        Directories = 2
    }

    private static readonly TimeSpan RegexTimeout = TimeSpan.FromSeconds(1);

    private static readonly string[] DefaultVcsPatterns =
    [
        ".svn", "_svn", "CVS", "_darcs", ".arch-params", ".monotone", ".bzr", ".git", ".hg"
    ];

    private readonly List<string> _dirs = [];
    private readonly List<NumberComparator> _depths = [];
    private readonly List<Regex> _names = [];
    private readonly List<Regex> _notNames = [];
    private readonly List<Regex> _paths = [];
    private readonly List<Regex> _notPaths = [];
    private readonly List<Regex> _contains = [];
    private readonly List<Regex> _notContains = [];
    private readonly List<NumberComparator> _sizes = [];
    private readonly List<DateComparator> _dates = [];
    private readonly List<Func<SplFileInfo, bool>> _filters = [];
    private readonly HashSet<string> _exclude = new(StringComparer.Ordinal);
    private readonly HashSet<string> _vcsPatterns = new(DefaultVcsPatterns, StringComparer.Ordinal);
    private readonly List<IEnumerable<SplFileInfo>> _iterators = [];

    private Mode _mode = Mode.None;
    private bool _ignoreDotFiles = true;
    private bool _ignoreVcs = true;
    private bool _ignoreVcsIgnored;
    private bool _ignoreUnreadableDirs;
    private bool _followLinks;
    private bool _reverseSorting;
    private Comparison<SplFileInfo>? _sort;

    public static Finder Create() => new();

    public Finder Directories()
    {
        _mode = Mode.Directories;
        return this;
    }

    public Finder Files()
    {
        _mode = Mode.Files;
        return this;
    }

    public Finder Depth(params string[] levels)
    {
        ArgumentNullException.ThrowIfNull(levels);
        foreach (var level in levels)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(level);
            var rangeIdx = level.IndexOf("..", StringComparison.Ordinal);
            if (rangeIdx > 0)
            {
                var min = level[..rangeIdx].Trim();
                var max = level[(rangeIdx + 2)..].Trim();
                _depths.Add(new NumberComparator($">= {min}"));
                _depths.Add(new NumberComparator($"<= {max}"));
            }
            else
            {
                _depths.Add(new NumberComparator(level));
            }
        }

        return this;
    }

    public Finder Date(params string[] dates)
    {
        ArgumentNullException.ThrowIfNull(dates);
        foreach (var date in dates)
        {
            _dates.Add(new DateComparator(date));
        }

        return this;
    }

    public Finder Name(params string[] patterns)
    {
        ArgumentNullException.ThrowIfNull(patterns);
        foreach (var pattern in patterns)
        {
            _names.Add(ToRegex(pattern));
        }

        return this;
    }

    public Finder NotName(params string[] patterns)
    {
        ArgumentNullException.ThrowIfNull(patterns);
        foreach (var pattern in patterns)
        {
            _notNames.Add(ToRegex(pattern));
        }

        return this;
    }

    public Finder Path(params string[] patterns)
    {
        ArgumentNullException.ThrowIfNull(patterns);
        foreach (var pattern in patterns)
        {
            _paths.Add(ToPathRegex(pattern));
        }

        return this;
    }

    public Finder NotPath(params string[] patterns)
    {
        ArgumentNullException.ThrowIfNull(patterns);
        foreach (var pattern in patterns)
        {
            _notPaths.Add(ToPathRegex(pattern));
        }

        return this;
    }

    public Finder Contains(params string[] patterns)
    {
        ArgumentNullException.ThrowIfNull(patterns);
        foreach (var pattern in patterns)
        {
            _contains.Add(ToContentRegex(pattern));
        }

        return this;
    }

    public Finder NotContains(params string[] patterns)
    {
        ArgumentNullException.ThrowIfNull(patterns);
        foreach (var pattern in patterns)
        {
            _notContains.Add(ToContentRegex(pattern));
        }

        return this;
    }

    public Finder Size(params string[] sizes)
    {
        ArgumentNullException.ThrowIfNull(sizes);
        foreach (var size in sizes)
        {
            _sizes.Add(new NumberComparator(size));
        }

        return this;
    }

    public Finder Exclude(params string[] dirs)
    {
        ArgumentNullException.ThrowIfNull(dirs);
        foreach (var dir in dirs)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(dir);
            _exclude.Add(SplFileInfo.NormalizeSlashes(dir));
        }

        return this;
    }

    public Finder IgnoreDotFiles(bool ignoreDotFiles = true)
    {
        _ignoreDotFiles = ignoreDotFiles;
        return this;
    }

    public Finder IgnoreVCS(bool ignoreVcs = true)
    {
        _ignoreVcs = ignoreVcs;
        return this;
    }

    public Finder IgnoreVCSIgnored(bool ignoreVcsIgnored = true)
    {
        _ignoreVcsIgnored = ignoreVcsIgnored;
        return this;
    }

    public Finder AddVCSPattern(params string[] patterns)
    {
        ArgumentNullException.ThrowIfNull(patterns);
        foreach (var pattern in patterns)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(pattern);
            _vcsPatterns.Add(pattern);
        }

        return this;
    }

    public Finder IgnoreUnreadableDirs(bool ignore = true)
    {
        _ignoreUnreadableDirs = ignore;
        return this;
    }

    public Finder FollowLinks(bool followLinks = true)
    {
        _followLinks = followLinks;
        return this;
    }

    public Finder Filter(Func<SplFileInfo, bool> filter)
    {
        ArgumentNullException.ThrowIfNull(filter);
        _filters.Add(filter);
        return this;
    }

    public Finder Sort(Comparison<SplFileInfo> comparison)
    {
        ArgumentNullException.ThrowIfNull(comparison);
        _sort = comparison;
        return this;
    }

    public Finder SortByName(bool useNaturalSort = false)
    {
        _sort = useNaturalSort
            ? NaturalNameComparison
            : static (a, b) => string.Compare(a.RelativePathname, b.RelativePathname, StringComparison.Ordinal);
        return this;
    }

    public Finder SortByExtension()
    {
        _sort = static (a, b) =>
        {
            var extCmp = string.Compare(a.Extension, b.Extension, StringComparison.Ordinal);
            return extCmp != 0 ? extCmp : string.Compare(a.RelativePathname, b.RelativePathname, StringComparison.Ordinal);
        };
        return this;
    }

    public Finder SortByType()
    {
        _sort = static (a, b) =>
        {
            if (a.IsDir != b.IsDir)
            {
                return a.IsDir ? -1 : 1;
            }

            return string.Compare(a.RelativePathname, b.RelativePathname, StringComparison.Ordinal);
        };
        return this;
    }

    public Finder SortBySize()
    {
        _sort = static (a, b) =>
        {
            var cmp = a.Size.CompareTo(b.Size);
            return cmp != 0 ? cmp : string.Compare(a.RelativePathname, b.RelativePathname, StringComparison.Ordinal);
        };
        return this;
    }

    public Finder SortByAccessedTime()
    {
        _sort = static (a, b) =>
        {
            var cmp = a.LastAccessTimeUtc.CompareTo(b.LastAccessTimeUtc);
            return cmp != 0 ? cmp : string.Compare(a.RelativePathname, b.RelativePathname, StringComparison.Ordinal);
        };
        return this;
    }

    public Finder SortByChangedTime()
    {
        _sort = static (a, b) =>
        {
            var cmp = a.CreationTimeUtc.CompareTo(b.CreationTimeUtc);
            return cmp != 0 ? cmp : string.Compare(a.RelativePathname, b.RelativePathname, StringComparison.Ordinal);
        };
        return this;
    }

    public Finder SortByModifiedTime()
    {
        _sort = static (a, b) =>
        {
            var cmp = a.LastWriteTimeUtc.CompareTo(b.LastWriteTimeUtc);
            return cmp != 0 ? cmp : string.Compare(a.RelativePathname, b.RelativePathname, StringComparison.Ordinal);
        };
        return this;
    }

    public Finder ReverseSorting()
    {
        _reverseSorting = !_reverseSorting;
        return this;
    }

    public Finder In(params string[] dirs)
    {
        ArgumentNullException.ThrowIfNull(dirs);
        foreach (var dir in dirs)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(dir);
            if (!Directory.Exists(dir))
            {
                throw new Exception.DirectoryNotFoundException($"The \"{dir}\" directory does not exist.");
            }

            _dirs.Add(System.IO.Path.GetFullPath(dir));
        }

        return this;
    }

    public Finder Append(IEnumerable<SplFileInfo> iterator)
    {
        ArgumentNullException.ThrowIfNull(iterator);
        _iterators.Add(iterator);
        return this;
    }

    public bool HasResults()
    {
        using var enumerator = EnumerateUnsorted().GetEnumerator();
        return enumerator.MoveNext();
    }

    public int Count() => this.EnumerableCount();

    public IEnumerator<SplFileInfo> GetEnumerator()
    {
        if (_dirs.Count == 0 && _iterators.Count == 0)
        {
            throw new InvalidOperationException("You must call one of In() or Append() methods before iterating over a Finder.");
        }

        if (_sort is null && !_reverseSorting)
        {
            return EnumerateUnsorted().GetEnumerator();
        }

        var list = EnumerateUnsorted().ToList();
        if (_sort is not null)
        {
            list.Sort(_sort);
        }

        if (_reverseSorting)
        {
            list.Reverse();
        }

        return list.GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private int EnumerableCount()
    {
        var count = 0;
        foreach (var _ in EnumerateUnsorted())
        {
            count++;
        }

        return count;
    }

    private IEnumerable<SplFileInfo> EnumerateUnsorted()
    {
        var maxDepth = ComputeMaxDepth();

        foreach (var rootDir in _dirs)
        {
            var visitedRealDirs = new HashSet<string>(StringComparer.Ordinal);
            var rootInfo = new DirectoryInfo(rootDir);
            visitedRealDirs.Add(ResolveRealPath(rootInfo));

            var initialGitignores = new List<(string BaseRelPath, Gitignore Rules)>();
            if (_ignoreVcsIgnored)
            {
                TryLoadGitignore(rootDir, string.Empty, initialGitignores);
            }

            foreach (var item in TraverseDirectory(rootDir, string.Empty, 0, maxDepth, visitedRealDirs, initialGitignores))
            {
                yield return item;
            }
        }

        foreach (var iterator in _iterators)
        {
            foreach (var item in iterator)
            {
                if (MatchesAllFilters(item, depth: 0))
                {
                    yield return item;
                }
            }
        }
    }

    private IEnumerable<SplFileInfo> TraverseDirectory(
        string currentFullDir,
        string currentRelDir,
        int depth,
        int? maxDepth,
        HashSet<string> visitedRealDirs,
        List<(string BaseRelPath, Gitignore Rules)> gitignores)
    {
        if (maxDepth.HasValue && depth > maxDepth.Value)
        {
            yield break;
        }

        FileSystemInfo[] entries;
        try
        {
            entries = new DirectoryInfo(currentFullDir).GetFileSystemInfos();
        }
        catch (UnauthorizedAccessException ex)
        {
            if (_ignoreUnreadableDirs)
            {
                yield break;
            }

            throw new Exception.AccessDeniedException($"Directory \"{currentFullDir}\" is not readable.", ex);
        }
        catch (System.IO.DirectoryNotFoundException)
        {
            yield break;
        }

        // Load local .gitignore if present
        var activeGitignores = gitignores;
        if (_ignoreVcsIgnored)
        {
            var gitignorePath = System.IO.Path.Combine(currentFullDir, ".gitignore");
            if (File.Exists(gitignorePath))
            {
                activeGitignores = [.. gitignores];
                TryLoadGitignore(currentFullDir, currentRelDir, activeGitignores);
            }
        }

        foreach (var entry in entries)
        {
            var name = entry.Name;
            var isSymlink = entry.LinkTarget is not null || (entry.Attributes & FileAttributes.ReparsePoint) != 0;

            if (isSymlink && !_followLinks)
            {
                continue;
            }

            // Resolve symlink target type when FollowLinks is enabled
            var effectiveEntry = entry;
            if (isSymlink && _followLinks)
            {
                try
                {
                    var resolved = entry.ResolveLinkTarget(returnFinalTarget: true);
                    if (resolved is null || !resolved.Exists)
                    {
                        continue;
                    }

                    effectiveEntry = resolved;
                }
                catch (IOException)
                {
                    continue;
                }
                catch (UnauthorizedAccessException)
                {
                    if (_ignoreUnreadableDirs)
                    {
                        continue;
                    }

                    throw;
                }
            }

            var isDir = effectiveEntry is DirectoryInfo;

            if (_ignoreDotFiles && name.StartsWith('.'))
            {
                continue;
            }

            if (_ignoreVcs && _vcsPatterns.Contains(name))
            {
                continue;
            }

            var relPathname = string.IsNullOrEmpty(currentRelDir) ? name : $"{currentRelDir}/{name}";

            if (isDir && (_exclude.Contains(name) || _exclude.Contains(relPathname)))
            {
                continue;
            }

            if (_ignoreVcsIgnored && IsIgnoredByGitignore(relPathname, isDir, activeGitignores))
            {
                continue;
            }

            var splFile = new SplFileInfo(effectiveEntry, currentRelDir, relPathname);

            if (MatchesAllFilters(splFile, depth))
            {
                yield return splFile;
            }

            if (isDir && (!maxDepth.HasValue || depth + 1 <= maxDepth.Value))
            {
                var realDirPath = ResolveRealPath(effectiveEntry);
                if (!visitedRealDirs.Add(realDirPath))
                {
                    // Prevent infinite symlink cycles
                    continue;
                }

                foreach (var child in TraverseDirectory(effectiveEntry.FullName, relPathname, depth + 1, maxDepth, visitedRealDirs, activeGitignores))
                {
                    yield return child;
                }
            }
        }
    }

    private bool MatchesAllFilters(SplFileInfo file, int depth)
    {
        if (_mode == Mode.Files && !file.IsFile)
        {
            return false;
        }

        if (_mode == Mode.Directories && !file.IsDir)
        {
            return false;
        }

        if (_depths.Count > 0 && !_depths.All(d => d.Test(depth)))
        {
            return false;
        }

        if (_notNames.Count > 0 && _notNames.Any(r => r.IsMatch(file.Name)))
        {
            return false;
        }

        if (_names.Count > 0 && !_names.Any(r => r.IsMatch(file.Name)))
        {
            return false;
        }

        if (_notPaths.Count > 0 && _notPaths.Any(r => r.IsMatch(file.RelativePathname)))
        {
            return false;
        }

        if (_paths.Count > 0 && !_paths.Any(r => r.IsMatch(file.RelativePathname)))
        {
            return false;
        }

        if (_sizes.Count > 0)
        {
            if (!file.IsFile || !_sizes.All(s => s.Test(file.Size)))
            {
                return false;
            }
        }

        if (_dates.Count > 0 && !_dates.All(d => d.Test(file.LastWriteTimeUtc)))
        {
            return false;
        }

        if (_contains.Count > 0 || _notContains.Count > 0)
        {
            if (!file.IsFile)
            {
                return false;
            }

            var content = file.GetContents();
            if (_notContains.Count > 0 && _notContains.Any(r => r.IsMatch(content)))
            {
                return false;
            }

            if (_contains.Count > 0 && !_contains.Any(r => r.IsMatch(content)))
            {
                return false;
            }
        }

        if (_filters.Count > 0 && !_filters.All(f => f(file)))
        {
            return false;
        }

        return true;
    }

    private int? ComputeMaxDepth()
    {
        if (_depths.Count == 0)
        {
            return null;
        }

        int? max = null;
        foreach (var d in _depths)
        {
            var target = Convert.ToInt32(d.Target, CultureInfo.InvariantCulture);
            int? bound = d.Operator switch
            {
                "==" => target,
                "<=" => target,
                "<" => target - 1,
                _ => null
            };

            if (bound.HasValue)
            {
                max = max.HasValue ? Math.Min(max.Value, bound.Value) : bound.Value;
            }
        }

        return max;
    }

    private static void TryLoadGitignore(string fullDir, string relDir, List<(string BaseRelPath, Gitignore Rules)> target)
    {
        var path = System.IO.Path.Combine(fullDir, ".gitignore");
        if (!File.Exists(path))
        {
            return;
        }

        var content = File.ReadAllText(path);
        var rules = Gitignore.Parse(content);
        target.Add((relDir, rules));
    }

    private static bool IsIgnoredByGitignore(string relPathname, bool isDir, List<(string BaseRelPath, Gitignore Rules)> chain)
    {
        var ignored = false;
        foreach (var (baseRelPath, rules) in chain)
        {
            var subPath = string.IsNullOrEmpty(baseRelPath)
                ? relPathname
                : relPathname.StartsWith(baseRelPath + "/", StringComparison.Ordinal)
                    ? relPathname[(baseRelPath.Length + 1)..]
                    : null;

            if (subPath is not null && rules.IsIgnored(subPath, isDir))
            {
                ignored = true;
            }
        }

        return ignored;
    }

    private static string ResolveRealPath(FileSystemInfo info)
    {
        try
        {
            var resolved = info.ResolveLinkTarget(returnFinalTarget: true);
            return resolved?.FullName ?? info.FullName;
        }
        catch
        {
            return info.FullName;
        }
    }

    private static Regex ToRegex(string pattern)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(pattern);
        if (TryParseDelimitedRegex(pattern, out var regex))
        {
            return regex;
        }

        return Glob.ToRegex(pattern, strictLeadingDot: false, strictWildcardSlash: true);
    }

    private static Regex ToPathRegex(string pattern)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(pattern);
        if (TryParseDelimitedRegex(pattern, out var regex))
        {
            return regex;
        }

        var normalized = SplFileInfo.NormalizeSlashes(pattern);
        var globPattern = Glob.ToRegexPattern(normalized, strictLeadingDot: false, strictWildcardSlash: true);
        // Strip leading '^' and trailing '$' so Path("foo/bar") matches subpaths like Symfony's MultiplePcreFilterIterator
        var unanchored = globPattern.TrimStart('^').TrimEnd('$');
        return new Regex(unanchored, RegexOptions.Compiled | RegexOptions.CultureInvariant, RegexTimeout);
    }

    private static Regex ToContentRegex(string pattern)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(pattern);
        if (TryParseDelimitedRegex(pattern, out var regex))
        {
            return regex;
        }

        return new Regex(Regex.Escape(pattern), RegexOptions.Compiled | RegexOptions.CultureInvariant, RegexTimeout);
    }

    private static bool TryParseDelimitedRegex(string pattern, out Regex regex)
    {
        regex = null!;
        if (pattern.Length < 2)
        {
            return false;
        }

        var delimiter = pattern[0];
        if (char.IsLetterOrDigit(delimiter) || char.IsWhiteSpace(delimiter) || delimiter is '\\' or '*' or '?' or '[' or '{' or '.')
        {
            return false;
        }

        // Find last unescaped delimiter
        var endIdx = -1;
        for (var i = pattern.Length - 1; i > 0; i--)
        {
            if (pattern[i] == delimiter)
            {
                var backslashes = 0;
                for (var j = i - 1; j > 0 && pattern[j] == '\\'; j--)
                {
                    backslashes++;
                }

                if (backslashes % 2 == 0)
                {
                    endIdx = i;
                    break;
                }
            }
        }

        if (endIdx <= 0)
        {
            return false;
        }

        var body = pattern[1..endIdx];
        var flags = pattern[(endIdx + 1)..];
        var options = RegexOptions.Compiled | RegexOptions.CultureInvariant;

        foreach (var flag in flags)
        {
            switch (flag)
            {
                case 'i':
                    options |= RegexOptions.IgnoreCase;
                    break;
                case 'm':
                    options |= RegexOptions.Multiline;
                    break;
                case 's':
                    options |= RegexOptions.Singleline;
                    break;
                case 'x':
                    options |= RegexOptions.IgnorePatternWhitespace;
                    break;
                default:
                    return false;
            }
        }

        regex = new Regex(body, options, RegexTimeout);
        return true;
    }

    private static int NaturalNameComparison(SplFileInfo a, SplFileInfo b)
    {
        var x = a.RelativePathname;
        var y = b.RelativePathname;
        var ix = 0;
        var iy = 0;

        while (ix < x.Length && iy < y.Length)
        {
            if (char.IsDigit(x[ix]) && char.IsDigit(y[iy]))
            {
                var startX = ix;
                while (ix < x.Length && char.IsDigit(x[ix])) ix++;
                var startY = iy;
                while (iy < y.Length && char.IsDigit(y[iy])) iy++;

                var numX = x[startX..ix].TrimStart('0');
                var numY = y[startY..iy].TrimStart('0');

                if (numX.Length != numY.Length)
                {
                    return numX.Length.CompareTo(numY.Length);
                }

                var digitCmp = string.Compare(numX, numY, StringComparison.Ordinal);
                if (digitCmp != 0)
                {
                    return digitCmp;
                }
            }
            else
            {
                var charCmp = x[ix].CompareTo(y[iy]);
                if (charCmp != 0)
                {
                    return charCmp;
                }

                ix++;
                iy++;
            }
        }

        return x.Length.CompareTo(y.Length);
    }
}
