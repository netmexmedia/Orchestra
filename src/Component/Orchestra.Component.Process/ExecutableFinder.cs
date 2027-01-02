using System.Runtime.InteropServices;

namespace Orchestra.Component.Process;

public class ExecutableFinder
{
    private readonly List<string> _suffixes = [".exe", ".bat", ".cmd", ".com"];

    public IReadOnlyList<string> Suffixes => _suffixes;

    public void SetSuffixes(IEnumerable<string> suffixes)
    {
        _suffixes.Clear();
        _suffixes.AddRange(suffixes);
    }

    public void AddSuffix(string suffix)
    {
        if (!string.IsNullOrEmpty(suffix) && !_suffixes.Contains(suffix, StringComparer.OrdinalIgnoreCase))
        {
            _suffixes.Add(suffix);
        }
    }

    public string? Find(string name, string? defaultResult = null, IEnumerable<string>? extraDirs = null)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return defaultResult;
        }

        var suffixes = GetEffectiveSuffixes();

        // If the name already includes a directory separator, check directly
        if (name.Contains(Path.DirectorySeparatorChar) || name.Contains(Path.AltDirectorySeparatorChar))
        {
            var resolved = ResolveInDirectory(Path.GetDirectoryName(name) ?? string.Empty, Path.GetFileName(name), suffixes);
            return resolved ?? defaultResult;
        }

        var searchDirs = new List<string>();
        var pathEnv = Environment.GetEnvironmentVariable("PATH");
        if (!string.IsNullOrEmpty(pathEnv))
        {
            searchDirs.AddRange(pathEnv.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
        }

        if (extraDirs is not null)
        {
            searchDirs.AddRange(extraDirs);
        }

        foreach (var dir in searchDirs)
        {
            if (string.IsNullOrWhiteSpace(dir))
            {
                continue;
            }

            var candidate = ResolveInDirectory(dir, name, suffixes);
            if (candidate is not null)
            {
                return candidate;
            }
        }

        return defaultResult;
    }

    private IReadOnlyList<string> GetEffectiveSuffixes()
    {
        if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            return [string.Empty];
        }

        var list = new List<string> { string.Empty };
        var pathExt = Environment.GetEnvironmentVariable("PATHEXT");
        if (!string.IsNullOrEmpty(pathExt))
        {
            foreach (var ext in pathExt.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                if (!list.Contains(ext, StringComparer.OrdinalIgnoreCase))
                {
                    list.Add(ext);
                }
            }
        }

        foreach (var suffix in _suffixes)
        {
            if (!list.Contains(suffix, StringComparer.OrdinalIgnoreCase))
            {
                list.Add(suffix);
            }
        }

        return list;
    }

    private static string? ResolveInDirectory(string directory, string fileName, IReadOnlyList<string> suffixes)
    {
        foreach (var suffix in suffixes)
        {
            var fullPath = Path.Combine(directory, fileName + suffix);
            if (File.Exists(fullPath) && IsExecutable(fullPath))
            {
                return Path.GetFullPath(fullPath);
            }
        }

        return null;
    }

    private static bool IsExecutable(string path)
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            return true;
        }

        try
        {
            var mode = File.GetUnixFileMode(path);
            return (mode & (UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute)) != 0;
        }
        catch
        {
            return false;
        }
    }
}
