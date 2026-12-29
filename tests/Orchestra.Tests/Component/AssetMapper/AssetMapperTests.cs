using Orchestra.Component.AssetMapper;
using Orchestra.Component.AssetMapper.Controller;
using Orchestra.Component.AssetMapper.Exception;
using Orchestra.Component.HttpFoundation;
using Orchestra.Contracts.Routing.Exception;
using Xunit;

namespace Orchestra.Tests.Component.AssetMapper;

public class AssetMapperTests : IDisposable
{
    private readonly string _assetsDir;

    public AssetMapperTests()
    {
        _assetsDir = Path.Combine(Path.GetTempPath(), $"orchestra_assets_{Guid.NewGuid():N}");
        Directory.CreateDirectory(Path.Combine(_assetsDir, "styles"));
    }

    public void Dispose()
    {
        if (Directory.Exists(_assetsDir))
            Directory.Delete(_assetsDir, recursive: true);
    }

    [Fact]
    public void GetPublicPath_Appends8CharDigest_And_ResolvePhysicalFile_FindsOriginal()
    {
        var cssPath = Path.Combine(_assetsDir, "styles", "app.css");
        File.WriteAllText(cssPath, "body { color: #111; }");

        var mapper = new LocalAssetMapper(_assetsDir);
        var publicPath = mapper.GetPublicPath("styles/app.css");

        Assert.StartsWith("/assets/styles/app-", publicPath);
        Assert.EndsWith(".css", publicPath);

        var relativePublic = publicPath["/assets/".Length..];
        var resolved = mapper.ResolvePhysicalFile(relativePublic);
        Assert.Equal(Path.GetFullPath(cssPath), resolved);
    }

    [Fact]
    public void ResolvePhysicalFile_PreservesHyphenatedNamesWithoutHexDigest_And_BlocksTraversal()
    {
        var jsPath = Path.Combine(_assetsDir, "app-calendar.js");
        File.WriteAllText(jsPath, "console.log('ok');");

        var mapper = new LocalAssetMapper(_assetsDir);

        Assert.Equal(Path.GetFullPath(jsPath), mapper.ResolvePhysicalFile("app-calendar.js"));
        Assert.Null(mapper.ResolvePhysicalFile("../outside.txt"));
    }

    [Fact]
    public async Task AssetController_ServesAssetWithImmutableCacheAndMimeType()
    {
        var jsPath = Path.Combine(_assetsDir, "app.js");
        File.WriteAllText(jsPath, "export const v = 1;");

        var mapper = new LocalAssetMapper(_assetsDir);
        var controller = new AssetController(mapper);
        var publicPath = mapper.GetPublicPath("app.js")["/assets/".Length..];

        var response = await controller.Serve(publicPath, CancellationToken.None);

        Assert.Equal(HttpStatusCodes.Ok, response.StatusCode);
        Assert.Equal("export const v = 1;", response.Content);
        Assert.Equal(AssetMapperConstants.JavaScriptMimeType, response.Headers.Get<string>(HttpHeaders.ContentType));
        Assert.Equal(AssetMapperConstants.ImmutableCacheControl, response.Headers.Get<string>(HttpHeaders.CacheControl));
    }

    [Fact]
    public async Task AssetController_ThrowsResourceNotFoundException_WhenMissing()
    {
        var controller = new AssetController(new LocalAssetMapper(_assetsDir));
        await Assert.ThrowsAsync<ResourceNotFoundException>(() => controller.Serve("missing.css", CancellationToken.None));

        var ex = new AssetNotFoundException("missing.css");
        Assert.IsAssignableFrom<IAssetMapperException>(ex);
    }
}
