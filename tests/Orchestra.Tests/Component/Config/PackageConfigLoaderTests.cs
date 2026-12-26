using Orchestra.Component.Config.Loader;

namespace Orchestra.Tests.Component.Config;

public sealed class PackageConfigLoaderTests
{
    [Fact]
    public void PackageConfigLoader_MergesBaseAndEnvironmentYaml()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"orchestra_cfg_{Guid.NewGuid():N}");
        Directory.CreateDirectory(Path.Combine(tempDir, "packages", "dev"));

        try
        {
            File.WriteAllText(Path.Combine(tempDir, "packages", "framework.yaml"), "framework:\n  default_locale: en\n  debug: false\n");
            File.WriteAllText(Path.Combine(tempDir, "packages", "dev", "framework.yaml"), "framework:\n  debug: true\n");

            var tree = new PackageConfigLoader(new YamlDotNetFileParser()).Load(tempDir, "dev");
            var fw = tree.GetSection("framework");

            Assert.Equal("en", fw.GetString("default_locale"));
            Assert.True(fw.GetBool("debug"));
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }
}