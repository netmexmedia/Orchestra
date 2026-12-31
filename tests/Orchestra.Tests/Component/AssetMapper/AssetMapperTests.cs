using System.Text;
using System.Text.Json;
using Orchestra.Component.AssetMapper;
using Orchestra.Component.AssetMapper.Compiler;
using Orchestra.Component.AssetMapper.Controller;
using Orchestra.Component.AssetMapper.Exception;
using Orchestra.Component.AssetMapper.ImportMap;
using Orchestra.Component.AssetMapper.Manifest;
using Orchestra.Component.HttpFoundation;
using Orchestra.Contracts.AssetMapper;
using Orchestra.Contracts.Routing.Exception;
using Orchestra.Contracts.Service;

namespace Orchestra.Tests.Component.AssetMapper;

public sealed class AssetMapperTests : IDisposable
{
    private readonly string _tempRoot;

    public AssetMapperTests()
    {
        _tempRoot = Path.Combine(Path.GetTempPath(), $"orchestra_assetmapper_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempRoot);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempRoot))
            Directory.Delete(_tempRoot, recursive: true);
    }

    private string WriteAsset(string relativePath, string content)
    {
        var full = Path.Combine(_tempRoot, relativePath.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full, content, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        return full;
    }

    private string WriteBinaryAsset(string relativePath, byte[] bytes)
    {
        var full = Path.Combine(_tempRoot, relativePath.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllBytes(full, bytes);
        return full;
    }

    [Fact]
    public void GetPublicPath_AppendsDigest_AndResolvesPhysicalFile()
    {
        var source = WriteAsset("js/app.js", "console.log('hello');");
        var mapper = new LocalAssetMapper(_tempRoot);

        var publicPath = mapper.GetPublicPath("js/app.js");

        Assert.StartsWith("/assets/js/app-", publicPath, StringComparison.Ordinal);
        Assert.EndsWith(".js", publicPath, StringComparison.Ordinal);

        var resolved = mapper.ResolvePhysicalFile(publicPath);
        Assert.Equal(Path.GetFullPath(source), resolved);
    }

    [Fact]
    public void GetPublicPath_MissingOrEmptyPath_ReturnsUndigestedFallback()
    {
        var mapper = new LocalAssetMapper(_tempRoot);

        Assert.Equal("/assets/", mapper.GetPublicPath(""));
        Assert.Equal("/assets/", mapper.GetPublicPath("   "));
        Assert.Equal("/assets/missing.js", mapper.GetPublicPath("/missing.js"));
        Assert.Null(mapper.ResolvePhysicalFile(""));
        Assert.Null(mapper.ResolvePhysicalFile("missing-12345678.js"));
    }

    [Fact]
    public void ResolvePhysicalFile_BlocksPathTraversal()
    {
        var outsideFile = Path.Combine(Path.GetTempPath(), $"secret_{Guid.NewGuid():N}.txt");
        File.WriteAllText(outsideFile, "secret");

        try
        {
            var mapper = new LocalAssetMapper(_tempRoot);
            var relativeEscape = $"../{Path.GetFileName(outsideFile)}";

            Assert.Equal($"/assets/{relativeEscape}", mapper.GetPublicPath(relativeEscape));
            Assert.Null(mapper.ResolvePhysicalFile(relativeEscape));
            Assert.Null(mapper.ResolvePhysicalFile("..\\..\\Windows\\win.ini"));
        }
        finally
        {
            if (File.Exists(outsideFile))
                File.Delete(outsideFile);
        }
    }

    [Fact]
    public void GetPublicPath_InvalidatesCacheWhenFileContentChanges()
    {
        var file = WriteAsset("styles/site.css", "body { color: red; }");
        var mapper = new LocalAssetMapper(_tempRoot);

        var firstPublicPath = mapper.GetPublicPath("styles/site.css");

        File.WriteAllText(file, "body { color: blue; font-weight: bold; }");
        File.SetLastWriteTimeUtc(file, DateTime.UtcNow.AddSeconds(5));

        var secondPublicPath = mapper.GetPublicPath("styles/site.css");

        Assert.NotEqual(firstPublicPath, secondPublicPath);
    }

    [Fact]
    public void Reset_ImplementsIResettableAndClearsCachedAssets()
    {
        WriteAsset("app.js", "export const x = 1;");
        var mapper = new LocalAssetMapper(_tempRoot);

        Assert.IsAssignableFrom<IResettable>(mapper);
        var assetBefore = mapper.GetAsset("app.js");
        Assert.NotNull(assetBefore);

        mapper.Reset();

        var assetAfter = mapper.GetAsset("app.js");
        Assert.NotNull(assetAfter);
        Assert.Equal(assetBefore.Digest, assetAfter.Digest);
    }

    [Fact]
    public void Repository_SupportsMultiplePathsAndNamespacePrefixes()
    {
        var appDir = Path.Combine(_tempRoot, "app");
        var vendorDir = Path.Combine(_tempRoot, "vendor");
        Directory.CreateDirectory(appDir);
        Directory.CreateDirectory(vendorDir);

        File.WriteAllText(Path.Combine(appDir, "main.js"), "import '@ui/button.js';");
        File.WriteAllText(Path.Combine(vendorDir, "button.js"), "export class Button {}");

        var repo = new AssetMapperRepository();
        repo.AddPath(appDir);
        repo.AddPath(vendorDir, namespacePrefix: "@ui", isVendor: true);

        var mapper = new LocalAssetMapper(repo);
        var vendorAsset = mapper.GetAsset("@ui/button.js");

        Assert.NotNull(vendorAsset);
        Assert.True(vendorAsset.IsVendor);
        Assert.StartsWith("/assets/@ui/button-", vendorAsset.PublicPath, StringComparison.Ordinal);
        Assert.Equal(2, mapper.AllAssets().Count());
    }

    [Fact]
    public void CssAssetUrlCompiler_RewritesRelativeUrlsAndAtImports_PreservingExternalUrls()
    {
        WriteBinaryAsset("images/logo.png", [0x89, 0x50, 0x4E, 0x47]);
        WriteAsset("styles/reset.css", "* { box-sizing: border-box; }");
        WriteAsset("styles/app.css", """
            @import "./reset.css";
            .logo { background: url('../images/logo.png?v=1#top'); }
            .ext { background: url('https://example.com'); }
            .data { background: url("data:image/svg+xml;utf8,<svg></svg>"); }
            """);

        var mapper = new LocalAssetMapper(_tempRoot);
        var logoPublic = mapper.GetPublicPath("images/logo.png");
        var resetPublic = mapper.GetPublicPath("styles/reset.css");

        var compiledCss = mapper.GetAsset("styles/app.css");
        Assert.NotNull(compiledCss?.Content);
        Assert.Contains($"@import \"{resetPublic}\";", compiledCss.Content, StringComparison.Ordinal);
        Assert.Contains($"url('{logoPublic}?v=1#top')", compiledCss.Content, StringComparison.Ordinal);
        Assert.Contains("url('https://example.com')", compiledCss.Content, StringComparison.Ordinal);
        Assert.Contains("url(\"data:image/svg+xml;utf8,<svg></svg>\")", compiledCss.Content, StringComparison.Ordinal);
    }

    [Fact]
    public void JavaScriptImportCompiler_RewritesRelativeImports_AndSourceMappingUrls()
    {
        WriteAsset("js/util.js", "export const add = (a, b) => a + b;");
        WriteAsset("js/app.js.map", "{\"version\":3}");
        WriteAsset("js/app.js", """
            import { add } from './util.js';
            const lazy = () => import('./util.js');
            console.log(add(1, 2));
            //# sourceMappingURL=app.js.map
            """);

        var mapper = new LocalAssetMapper(_tempRoot);
        var utilPublic = mapper.GetPublicPath("js/util.js");
        var mapPublic = mapper.GetPublicPath("js/app.js.map");
        var appAsset = mapper.GetAsset("js/app.js");

        Assert.NotNull(appAsset?.Content);
        Assert.Contains($"import {{ add }} from '{utilPublic}';", appAsset.Content, StringComparison.Ordinal);
        Assert.Contains($"import('{utilPublic}')", appAsset.Content, StringComparison.Ordinal);
        Assert.Contains($"//# sourceMappingURL={mapPublic}", appAsset.Content, StringComparison.Ordinal);
        Assert.NotNull(appAsset.JavaScriptImports);
        Assert.Contains(utilPublic, appAsset.JavaScriptImports);
    }

    [Fact]
    public void CircularAssetReferences_ThrowCircularAssetReferenceException()
    {
        WriteAsset("a.css", "@import './b.css';");
        WriteAsset("b.css", "@import './a.css';");

        var mapper = new LocalAssetMapper(_tempRoot);

        var ex = Assert.Throws<CircularAssetReferenceException>(() => mapper.GetAsset("a.css"));
        Assert.Contains("a.css", ex.ReferenceChain);
        Assert.Contains("b.css", ex.ReferenceChain);
    }

    [Fact]
    public void ImportMapGenerator_ParsesConfigGeneratesJsonAndRendersHtml()
    {
        WriteAsset("app.js", "import 'stimulus';");
        WriteAsset("styles/app.css", "body { margin: 0; }");

        var mapper = new LocalAssetMapper(_tempRoot);
        var jsonConfig = """
            {
                "app": {
                    "path": "app.js",
                    "entrypoint": true
                },
                "styles/app.css": {
                    "path": "styles/app.css",
                    "type": "css",
                    "entrypoint": true
                },
                "stimulus": {
                    "url": "https://example.com",
                    "preload": true,
                    "integrity": "sha384-abc123"
                }
            }
            """;

        var generator = ImportMapGenerator.FromJson(jsonConfig, mapper);
        var importMapJson = generator.GenerateJson();

        using var parsed = JsonDocument.Parse(importMapJson);
        var imports = parsed.RootElement.GetProperty("imports");
        Assert.Equal(mapper.GetPublicPath("app.js"), imports.GetProperty("app").GetString());
        Assert.Equal("https://example.com", imports.GetProperty("stimulus").GetString());
        Assert.Equal("sha384-abc123", parsed.RootElement.GetProperty("integrity").GetProperty("https://example.com").GetString());

        var html = generator.RenderHtml();
        Assert.Contains($"<link rel=\"stylesheet\" href=\"{mapper.GetPublicPath("styles/app.css")}\">", html, StringComparison.Ordinal);
        Assert.Contains("<script type=\"importmap\">", html, StringComparison.Ordinal);
        Assert.Contains("<link rel=\"modulepreload\" href=\"https://example.com\" integrity=\"sha384-abc123\" crossorigin=\"anonymous\">", html, StringComparison.Ordinal);
        Assert.Contains("<script type=\"module\">import 'app';</script>", html, StringComparison.Ordinal);
    }

    [Fact]
    public void ImportMapGenerator_ThrowsInvalidImportMapExceptionOnMalformedJson()
    {
        var mapper = new LocalAssetMapper(_tempRoot);

        Assert.Throws<InvalidImportMapException>(() => ImportMapGenerator.FromJson("{ invalid", mapper));
        Assert.Throws<InvalidImportMapException>(() => ImportMapGenerator.FromJson("""{"bad": {}}""", mapper));
    }

    [Fact]
    public void CompileToDirectory_WritesCompiledAssetsAndManifestJson()
    {
        WriteAsset("js/helper.js", "export const ok = true;");
        WriteAsset("js/entry.js", "import { ok } from './helper.js';");

        var mapper = new LocalAssetMapper(_tempRoot);
        var outDir = Path.Combine(_tempRoot, "public_build");

        var manifest = mapper.CompileToDirectory(outDir);
        var manifestFile = Path.Combine(outDir, AssetMapperConstants.DefaultManifestFileName);

        Assert.True(File.Exists(manifestFile));

        var reloadedManifest = AssetMapperManifest.FromJson(File.ReadAllText(manifestFile));
        var entryPublic = reloadedManifest.GetPublicPath("js/entry.js");
        Assert.NotNull(entryPublic);

        var compiledOnDisk = File.ReadAllText(Path.Combine(outDir, entryPublic["/assets/".Length..].Replace('/', Path.DirectorySeparatorChar)));
        Assert.Contains(reloadedManifest.GetPublicPath("js/helper.js")!, compiledOnDisk, StringComparison.Ordinal);

        var prodMapper = new LocalAssetMapper(new AssetMapperRepository(_tempRoot), manifest: manifest);
        Assert.Equal(entryPublic, prodMapper.GetPublicPath("js/entry.js"));
    }

    [Fact]
    public async Task AssetController_ServesCompiledTextBinaryAssetsAnd304NotModified()
    {
        WriteAsset("styles/main.css", "body { color: black; }");
        var pngHeader = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
        WriteBinaryAsset("img/icon.png", pngHeader);

        var mapper = new LocalAssetMapper(_tempRoot);
        var controller = new AssetController(mapper);

        var cssPublic = mapper.GetPublicPath("styles/main.css")["/assets/".Length..];
        var cssResponse = await controller.Serve(cssPublic);
        Assert.Equal(HttpStatusCodes.Ok, cssResponse.StatusCode);
        Assert.Equal(AssetMapperConstants.CssMimeType, cssResponse.Headers.Get<string>("Content-Type"));
        Assert.Equal(AssetMapperConstants.ImmutableCacheControl, cssResponse.Headers.Get<string>("Cache-Control"));
        Assert.Equal("nosniff", cssResponse.Headers.Get<string>("X-Content-Type-Options"));

        var etag = cssResponse.Headers.Get<string>("ETag");
        Assert.False(string.IsNullOrEmpty(etag));

        var conditionalRequest = new Request();
        conditionalRequest.Headers.Set("If-None-Match", etag);
        var notModified = await controller.Serve(cssPublic, conditionalRequest);
        Assert.Equal(HttpStatusCodes.NotModified, notModified.StatusCode);

        var pngPublic = mapper.GetPublicPath("img/icon.png")["/assets/".Length..];
        var pngResponse = await controller.Serve(pngPublic);
        Assert.Equal(HttpStatusCodes.Ok, pngResponse.StatusCode);
        Assert.Equal("image/png", pngResponse.Headers.Get<string>("Content-Type"));
        var streamed = Assert.IsType<StreamedResponse>(pngResponse);
        using var ms = new MemoryStream();
        await streamed.SendContentAsync(ms, CancellationToken.None);
        Assert.True(streamed.IsSent);
        Assert.Equal(pngHeader, ms.ToArray());

        await Assert.ThrowsAsync<ResourceNotFoundException>(() => controller.Serve("does-not-exist.js"));
    }
}
