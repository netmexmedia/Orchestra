using Orchestra.Contracts.Config;

namespace Orchestra.Component.Config.Resource;

public sealed class DirectoryResource(string directoryPath, string searchPattern = "*") : IResource
{
    public string ResourcePath { get; } = Path.GetFullPath(directoryPath);
    public string SearchPattern { get; } = searchPattern;

    public bool IsFresh(DateTimeOffset timestamp)
    {
        if (!Directory.Exists(ResourcePath))
            return false;

        var dirWrite = new DateTimeOffset(Directory.GetLastWriteTimeUtc(ResourcePath), TimeSpan.Zero);
        if (dirWrite > timestamp)
            return false;

        foreach (var entry in Directory.EnumerateFileSystemEntries(ResourcePath, SearchPattern, SearchOption.AllDirectories))
        {
            var entryWrite = new DateTimeOffset(File.GetLastWriteTimeUtc(entry), TimeSpan.Zero);
            if (entryWrite > timestamp)
                return false;
        }

        return true;
    }

    public override string ToString() => ResourcePath;
}