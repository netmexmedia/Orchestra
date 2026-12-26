using Orchestra.Component.Config.Definition;
using Orchestra.Component.Config.Exception;
using Orchestra.Component.Config.Loader;
using Orchestra.Component.DependencyInjection;
using Xunit;

namespace Orchestra.Tests.Component.Config;

public class ConfigTests : IDisposable
{
    private readonly string _tempDir;

    public ConfigTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"orchestra_cfg_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
            Directory.Delete(_tempDir, recursive: true);
    }

    public interface ITestMailer { string Host { get; } }
    public class TestMailer(string host) : ITestMailer { public string Host { get; } = host; }
    public class NullaryService { }

    public interface ITestBundle { }
    public class AlwaysBundle : ITestBundle { }
    public class DevOnlyBundle : ITestBundle { }
    public class ProdOnlyBundle : ITestBundle { }

    [Fact]
    public void ConfigurationTree_ReadsTypedValues_And_ResolvesEnvPlaceholders()
    {
        Environment.SetEnvironmentVariable("ORCHESTRA_CFG_HOST", "smtp.example.test");
        try
        {
            var tree = new ConfigurationTree(new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            {
                ["mailer"] = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
                {
                    ["host"] = "%env(ORCHESTRA_CFG_HOST)%",
                    ["port"] = "587",
                    ["tls"] = "true",
                    ["tags"] = new List<object?> { "core", "%env(ORCHESTRA_CFG_HOST)%" }
                }
            });

            var section = tree.GetSection("mailer");
            Assert.Equal("smtp.example.test", section.GetString("host"));
            Assert.Equal(587, section.GetInt("port"));
            Assert.True(section.GetBool("tls"));
            Assert.Equal(["core", "smtp.example.test"], section.GetStringList("tags"));
            Assert.Equal("fallback", section.GetString("missing", "fallback"));
        }
        finally
        {
            Environment.SetEnvironmentVariable("ORCHESTRA_CFG_HOST", null);
        }
    }

    [Fact]
    public void PackageConfigLoader_DeepMerges_BaseAndEnvironmentYaml()
    {
        var packagesDir = Path.Combine(_tempDir, "packages");
        var prodDir = Path.Combine(packagesDir, "prod");
        Directory.CreateDirectory(prodDir);

        File.WriteAllText(Path.Combine(packagesDir, "framework.yaml"), """
            framework:
              secret: dev-secret
              debug: true
            """);

        File.WriteAllText(Path.Combine(prodDir, "framework.yaml"), """
            framework:
              debug: false
            """);

        var loader = new PackageConfigLoader(new YamlDotNetFileParser());
        var tree = loader.Load(_tempDir, "prod");

        var framework = tree.GetSection("framework");
        Assert.Equal("dev-secret", framework.GetString("secret"));
        Assert.False(framework.GetBool("debug"));
    }

    [Fact]
    public void BundlesYamlLoader_FiltersBundlesByEnvironment()
    {
        File.WriteAllText(Path.Combine(_tempDir, "bundles.yaml"), $"""
            bundles:
              {typeof(AlwaysBundle).FullName}: [all]
              {typeof(DevOnlyBundle).FullName}: [dev]
              {typeof(ProdOnlyBundle).FullName}: [prod]
            """);

        var loader = new BundlesYamlLoader(new YamlDotNetFileParser(), new AppDomainTypeResolver());
        var devBundles = loader.Load<ITestBundle>(_tempDir, "dev");

        Assert.Equal(2, devBundles.Count);
        Assert.Contains(devBundles, b => b is AlwaysBundle);
        Assert.Contains(devBundles, b => b is DevOnlyBundle);
        Assert.DoesNotContain(devBundles, b => b is ProdOnlyBundle);
    }

    [Fact]
    public void YamlServiceLoader_RegistersServices_Parameters_Arguments_Tags_And_Aliases()
    {
        File.WriteAllText(Path.Combine(_tempDir, "services.yaml"), $"""
            parameters:
              mail.host: localhost

            services:
              {typeof(NullaryService).FullName}: ~
              {typeof(TestMailer).FullName}:
                arguments:
                  - '%mail.host%'
                tags:
                  - simple.tag
                  - name: custom.tag
                    priority: 10
              {typeof(ITestMailer).FullName}: '@{typeof(TestMailer).FullName}'
            """);

        var container = new ContainerBuilder();
        var loader = new YamlServiceLoader(new YamlDotNetFileParser(), new AppDomainTypeResolver());
        loader.Load(_tempDir, container, "dev");
        container.Compile();

        Assert.True(container.Has(typeof(NullaryService)));
        var mailer = container.Get<ITestMailer>();
        Assert.Equal("localhost", mailer.Host);

        var tagged = container.FindTaggedServiceIds("custom.tag").Single();
        Assert.Equal(10, tagged.Tag.GetAttribute("priority", 0));
    }

    [Fact]
    public void YamlServiceLoader_UnknownImplementationClass_ThrowsTypeResolutionException()
    {
        File.WriteAllText(Path.Combine(_tempDir, "services.yaml"), $"""
            services:
              {typeof(ITestMailer).FullName}:
                class: Orchestra.NonExistent.MissingMailer
            """);

        var container = new ContainerBuilder();
        var loader = new YamlServiceLoader(new YamlDotNetFileParser(), new AppDomainTypeResolver());

        var ex = Assert.Throws<TypeResolutionException>(() => loader.Load(_tempDir, container, "dev"));
        Assert.IsAssignableFrom<IConfigException>(ex);
    }
}
