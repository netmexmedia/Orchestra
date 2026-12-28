using System.Text.Json;
using Orchestra.Component.Config.Resource;
using Orchestra.Contracts.Config;

namespace Orchestra.Component.Config;

public sealed class ConfigCache(string filePath, bool debug)
{
    private sealed record ResourceMetaEntry(string Type, string Path, string? Pattern = null);

    public string FilePath { get; } = Path.GetFullPath(filePath);
    public string MetaFilePath => $"{FilePath}.meta";
    public bool IsDebug => debug;

    public bool IsFresh()
    {
        if (!File.Exists(FilePath))
            return false;

        if (!debug)
            return true;

        if (!File.Exists(MetaFilePath))
            return false;

        var cacheTimestamp = new DateTimeOffset(File.GetLastWriteTimeUtc(FilePath), TimeSpan.Zero);

        List<ResourceMetaEntry>? entries;
        try
        {
            var json = File.ReadAllText(MetaFilePath);
            entries = JsonSerializer.Deserialize<List<ResourceMetaEntry>>(json);
        }
        catch
        {
            return false;
        }

        if (entries is null)
            return false;

        foreach (var entry in entries)
        {
            IResource resource = entry.Type switch
            {
                nameof(DirectoryResource) => new DirectoryResource(entry.Path, entry.Pattern ?? "*"),
                _ => new FileResource(entry.Path)
            };

            if (!resource.IsFresh(cacheTimestamp))
                return false;
        }

        return true;
    }

    public void Write(string content, IEnumerable<IResource>? resources = null)
    {
        var directory = Path.GetDirectoryName(FilePath);
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        var tempFile = $"{FilePath}.{Guid.NewGuid():N}.tmp";
        File.WriteAllText(tempFile, content);
        File.Move(tempFile, FilePath, overwrite: true);

        if (debug && resources is not null)
        {
            var entries = resources.Select(r => r switch
            {
                DirectoryResource dir => new ResourceMetaEntry(nameof(DirectoryResource), dir.ResourcePath, dir.SearchPattern),
                _ => new ResourceMetaEntry(nameof(FileResource), r.ResourcePath)
            }).ToList();

            var metaTemp = $"{MetaFilePath}.{Guid.NewGuid():N}.tmp";
            File.WriteAllText(metaTemp, JsonSerializer.Serialize(entries));
            File.Move(metaTemp, MetaFilePath, overwrite: true);
        }
    }
}
