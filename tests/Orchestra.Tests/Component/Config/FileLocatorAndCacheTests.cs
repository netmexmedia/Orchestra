using Orchestra.Component.Config;
using Orchestra.Component.Config.Exception;
using Orchestra.Component.Config.Resource;
using Xunit;

namespace Orchestra.Tests.Component.Config;

public sealed class FileLocatorAndCacheTests : IDisposable
{
    private readonly string _tempDir;

    public FileLocatorAndCacheTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"orchestra_cfg_cache_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
            Directory.Delete(_tempDir, recursive: true);
    }

    [Fact]
    public void FileLocator_FindsFilesAcrossSearchPaths_And_ThrowsWhenMissing()
    {
        var dirA = Path.Combine(_tempDir, "a");
        var dirB = Path.Combine(_tempDir, "b");
        Directory.CreateDirectory(dirA);
        Directory.CreateDirectory(dirB);

        var fileInB = Path.Combine(dirB, "routes.yaml");
        File.WriteAllText(fileInB, "routes: []");

        var locator = new FileLocator([dirA, dirB]);
        Assert.Equal(Path.GetFullPath(fileInB), locator.Locate("routes.yaml"));

        var ex = Assert.Throws<FileLocatorFileNotFoundException>(() => locator.Locate("missing.yaml"));
        Assert.IsAssignableFrom<IConfigException>(ex);
    }

    [Fact]
    public void ConfigCache_TracksFileAndDirectoryResourceFreshnessInDebugMode()
    {
        var configDir = Path.Combine(_tempDir, "config");
        Directory.CreateDirectory(configDir);

        var routesFile = Path.Combine(configDir, "routes.yaml");
        File.WriteAllText(routesFile, "routes: []");

        var cacheFile = Path.Combine(_tempDir, "cache", "compiled.json");
        var cache = new ConfigCache(cacheFile, debug: true);
        Assert.False(cache.IsFresh());

        cache.Write("{\"ok\":true}", [new FileResource(routesFile), new DirectoryResource(configDir, "*.yaml")]);
        Assert.True(cache.IsFresh());

        File.SetLastWriteTimeUtc(routesFile, DateTime.UtcNow.AddMinutes(5));
        Assert.False(cache.IsFresh());
    }
}
