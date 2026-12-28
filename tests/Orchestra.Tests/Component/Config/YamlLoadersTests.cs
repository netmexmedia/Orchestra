using Orchestra.Component.Config.Exception;
using Orchestra.Component.Config.Loader;
using Orchestra.Component.DependencyInjection;
using Xunit;

namespace Orchestra.Tests.Component.Config;

public sealed class YamlLoadersTests : IDisposable
{
    private readonly string _tempDir;

    public YamlLoadersTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"orchestra_cfg_loaders_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
            Directory.Delete(_tempDir, recursive: true);
    }

    public interface ITestMailer { string Host { get; } }
    public sealed class TestMailer(string host) : ITestMailer { public string Host { get; } = host; }
    public sealed class NullaryService { }

    public interface ITestBundle { }
    public sealed class AlwaysBundle : ITestBundle { }
    public sealed class DevOnlyBundle : ITestBundle { }
    public sealed class ProdOnlyBundle : ITestBundle { }

    public sealed class ServiceWithOptionalTrailingParams(
        string endpoint,
        int timeoutSeconds = 30,
        bool retryEnabled = true)
    {
        public string Endpoint { get; } = endpoint;
        public int TimeoutSeconds { get; } = timeoutSeconds;
        public bool RetryEnabled { get; } = retryEnabled;
    }

    public sealed class ServiceWithMixedDeps(
        ServiceWithOptionalTrailingParams client,
        string region,
        int maxAttempts = 5)
    {
        public ServiceWithOptionalTrailingParams Client { get; } = client;
        public string Region { get; } = region;
        public int MaxAttempts { get; } = maxAttempts;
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
    public void BundlesYamlLoader_FiltersByEnvironment_And_ThrowsWhenBundleClassMissing()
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

        File.WriteAllText(Path.Combine(_tempDir, "bundles.yaml"), """
            bundles:
              Orchestra.NonExistent.MissingBundle: [all]
            """);

        Assert.Throws<TypeResolutionException>(() => loader.Load<ITestBundle>(_tempDir, "dev"));
    }

    [Fact]
    public void YamlServiceLoader_RegistersServices_Parameters_Tags_Aliases_And_Imports()
    {
        File.WriteAllText(Path.Combine(_tempDir, "imported.yaml"), """
            parameters:
              mail.host: localhost
            """);

        File.WriteAllText(Path.Combine(_tempDir, "services.yaml"), $"""
            imports:
              - resource: imported.yaml
              - resource: missing_optional.yaml
                ignore_errors: true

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
    public void YamlServiceLoader_BindsOptionalTrailingParameters_And_NamedArguments()
    {
        File.WriteAllText(Path.Combine(_tempDir, "services.yaml"), $"""
            services:
              {typeof(ServiceWithOptionalTrailingParams).FullName}:
                arguments:
                  - 'https://orchestra.test'
              {typeof(ServiceWithMixedDeps).FullName}:
                arguments:
                  $region: 'eu-west-1'
            """);

        var container = new ContainerBuilder();
        var loader = new YamlServiceLoader(new YamlDotNetFileParser(), new AppDomainTypeResolver());
        loader.Load(_tempDir, container, "prod");
        container.Compile();

        var optionalService = container.Get<ServiceWithOptionalTrailingParams>();
        Assert.Equal("https://orchestra.test", optionalService.Endpoint);
        Assert.Equal(30, optionalService.TimeoutSeconds);
        Assert.True(optionalService.RetryEnabled);

        var mixedService = container.Get<ServiceWithMixedDeps>();
        Assert.Same(optionalService, mixedService.Client);
        Assert.Equal("eu-west-1", mixedService.Region);
        Assert.Equal(5, mixedService.MaxAttempts);
    }

    [Fact]
    public void YamlServiceLoader_UnknownServiceOrImplementationClass_ThrowsTypeResolutionException()
    {
        File.WriteAllText(Path.Combine(_tempDir, "services.yaml"), $"""
            services:
              {typeof(ITestMailer).FullName}:
                class: Orchestra.NonExistent.MissingMailer
            """);

        var loader = new YamlServiceLoader(new YamlDotNetFileParser(), new AppDomainTypeResolver());
        var ex1 = Assert.Throws<TypeResolutionException>(() => loader.Load(_tempDir, new ContainerBuilder(), "dev"));
        Assert.IsAssignableFrom<IConfigException>(ex1);

        File.WriteAllText(Path.Combine(_tempDir, "services.yaml"), """
            services:
              Orchestra.NonExistent.UnknownService: ~
            """);

        var ex2 = Assert.Throws<TypeResolutionException>(() => loader.Load(_tempDir, new ContainerBuilder(), "dev"));
        Assert.IsAssignableFrom<IConfigException>(ex2);
    }
}
