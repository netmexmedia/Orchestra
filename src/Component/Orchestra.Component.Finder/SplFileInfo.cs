namespace Orchestra.Component.Finder;

public sealed class SplFileInfo
{
    private readonly FileSystemInfo _info;

    public SplFileInfo(string fullPath, string relativePath, string relativePathname)
        : this(CreateFileSystemInfo(fullPath), relativePath, relativePathname)
    {
    }

    public SplFileInfo(FileSystemInfo info, string relativePath, string relativePathname)
    {
        _info = info ?? throw new ArgumentNullException(nameof(info));
        RelativePath = NormalizeSlashes(relativePath ?? string.Empty);
        RelativePathname = NormalizeSlashes(relativePathname ?? string.Empty);
    }

    public FileSystemInfo InnerInfo => _info;

    public string RelativePath { get; }

    public string RelativePathname { get; }

    public string FullName => _info.FullName;

    public string Name => _info.Name;

    public string Extension
    {
        get
        {
            if (IsDir)
            {
                return string.Empty;
            }

            var ext = System.IO.Path.GetExtension(_info.Name);
            return ext.StartsWith('.') ? ext[1..] : ext;
        }
    }

    public string FilenameWithoutExtension => System.IO.Path.GetFileNameWithoutExtension(_info.Name);

    public bool Exists => _info.Exists;

    public bool IsFile => _info is FileInfo;

    public bool IsDir => _info is DirectoryInfo;

    public bool IsLink => _info.LinkTarget is not null || (_info.Attributes & FileAttributes.ReparsePoint) != 0;

    public string? LinkTarget => _info.LinkTarget;

    public long Size => _info is FileInfo file ? file.Length : 0L;

    public DateTime CreationTimeUtc => _info.CreationTimeUtc;

    public DateTime LastAccessTimeUtc => _info.LastAccessTimeUtc;

    public DateTime LastWriteTimeUtc => _info.LastWriteTimeUtc;

    public string GetContents()
    {
        if (!IsFile)
        {
            throw new InvalidOperationException($"Cannot read contents of directory '{FullName}'.");
        }

        return File.ReadAllText(FullName);
    }

    public Task<string> GetContentsAsync(CancellationToken cancellationToken = default)
    {
        if (!IsFile)
        {
            throw new InvalidOperationException($"Cannot read contents of directory '{FullName}'.");
        }

        return File.ReadAllTextAsync(FullName, cancellationToken);
    }

    public override string ToString() => FullName;

    private static FileSystemInfo CreateFileSystemInfo(string fullPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fullPath);
        return Directory.Exists(fullPath) ? new DirectoryInfo(fullPath) : new FileInfo(fullPath);
    }

    internal static string NormalizeSlashes(string path) => path.Replace('\\', '/').Trim('/');
}
