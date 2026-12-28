using Orchestra.Component.Config.Exception;
using Orchestra.Contracts.Config;

namespace Orchestra.Component.Config;

public sealed class FileLocator : IFileLocator
{
    private readonly IReadOnlyList<string> _paths;

    public FileLocator(string path)
        : this([path])
    {
    }

    public FileLocator(IEnumerable<string> paths)
    {
        _paths = paths.Where(p => !string.IsNullOrWhiteSpace(p)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }

    public IReadOnlyList<string> Paths => _paths;

    public string Locate(string name, string? currentPath = null)
    {
        var matches = LocateAll(name, currentPath);
        return matches[0];
    }

    public IReadOnlyList<string> LocateAll(string name, string? currentPath = null)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new FileLocatorFileNotFoundException("An empty file name is not valid to be located.", name, _paths);

        if (Path.IsPathRooted(name))
        {
            if (!File.Exists(name) && !Directory.Exists(name))
                throw new FileLocatorFileNotFoundException($"The file \"{name}\" does not exist.", name, _paths);

            return [Path.GetFullPath(name)];
        }

        var searchPaths = new List<string>();
        if (!string.IsNullOrWhiteSpace(currentPath))
            searchPaths.Add(currentPath);

        foreach (var path in _paths)
        {
            if (!searchPaths.Contains(path, StringComparer.OrdinalIgnoreCase))
                searchPaths.Add(path);
        }

        var found = new List<string>();
        var checkedFiles = new List<string>();

        foreach (var dir in searchPaths)
        {
            var candidate = Path.GetFullPath(Path.Combine(dir, name));
            checkedFiles.Add(candidate);

            if ((File.Exists(candidate) || Directory.Exists(candidate)) &&
                !found.Contains(candidate, StringComparer.OrdinalIgnoreCase))
            {
                found.Add(candidate);
            }
        }

        if (found.Count == 0)
        {
            var searchedInfo = checkedFiles.Count > 0
                ? $" (in: {string.Join(", ", checkedFiles)})"
                : string.Empty;

            throw new FileLocatorFileNotFoundException(
                $"The file \"{name}\" does not exist{searchedInfo}.",
                name,
                searchPaths);
        }

        return found;
    }
}
