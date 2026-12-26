using Orchestra.Component.AssetMapper;

namespace Orchestra.Tests.Component.AssetMapper;

public sealed class LocalAssetMapperTests
{
    [Fact]
    public void LocalAssetMapper_ComputesContentHash_And_ResolvesPhysicalFile()
    {
        var tempAssets = Path.Combine(Path.GetTempPath(), $"orchestra_assets_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempAssets);

        try
        {
            var cssPath = Path.Combine(tempAssets, "app.css");
            File.WriteAllText(cssPath, "body { color: #111; }");

            var mapper = new LocalAssetMapper(tempAssets);
            var publicUrl = mapper.GetPublicPath("app.css");

            Assert.StartsWith("/assets/app-", publicUrl);
            Assert.EndsWith(".css", publicUrl);

            var requestedRelPath = publicUrl["/assets/".Length..];
            var resolved = mapper.ResolvePhysicalFile(requestedRelPath);
            Assert.Equal(cssPath, resolved);
        }
        finally
        {
            Directory.Delete(tempAssets, recursive: true);
        }
    }
}