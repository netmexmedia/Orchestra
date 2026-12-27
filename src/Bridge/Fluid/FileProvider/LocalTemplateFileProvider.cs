using Fluid;

namespace Orchestra.Bridge.Fluid.FileProvider;

public sealed class LocalTemplateFileProvider(string rootDirectory) : ITemplateFileProvider
{
    private readonly string _root = Path.GetFullPath(rootDirectory);

    public ValueTask<TemplateSourceInfo?> GetFileInfoAsync(
        string subpath,
        TemplateContext context,
        CancellationToken cancellationToken = default)
    {
        var fullPath = Path.Combine(_root, subpath.TrimStart('/', '\\').Replace('/', Path.DirectorySeparatorChar));
        if (!File.Exists(fullPath))
            return ValueTask.FromResult<TemplateSourceInfo?>(null);

        var info = new TemplateSourceInfo(
            File.GetLastWriteTimeUtc(fullPath),
            _ => ValueTask.FromResult<Stream>(File.OpenRead(fullPath)));

        return ValueTask.FromResult<TemplateSourceInfo?>(info);
    }
}