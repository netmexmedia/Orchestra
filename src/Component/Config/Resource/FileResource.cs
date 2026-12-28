using Orchestra.Contracts.Config;

namespace Orchestra.Component.Config.Resource;

public sealed class FileResource(string resourcePath) : IResource
{
    public string ResourcePath { get; } = Path.GetFullPath(resourcePath);

    public bool IsFresh(DateTimeOffset timestamp)
    {
        if (!File.Exists(ResourcePath))
            return false;

        var lastWrite = new DateTimeOffset(File.GetLastWriteTimeUtc(ResourcePath), TimeSpan.Zero);
        return lastWrite <= timestamp;
    }

    public override string ToString() => ResourcePath;
}