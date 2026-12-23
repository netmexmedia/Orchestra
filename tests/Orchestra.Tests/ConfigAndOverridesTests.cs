using Orchestra.Component.Config.Loader;
using Orchestra.Component.DependencyInjection;

namespace Orchestra.Tests;

public class ConfigAndOverridesTests
{
    public interface IGreeter { string Greet(); }
    public class DefaultGreeter : IGreeter { public string Greet() => "default"; }
    public class CustomGreeter : IGreeter { public string Greet() => "custom"; }
    public class UppercaseGreeterDecorator(IGreeter inner) : IGreeter { public string Greet() => inner.Greet().ToUpperInvariant(); }

    [Fact]
    public void TryRegister_DoesNotOverwriteExistingRegistration()
    {
        var container = new ContainerBuilder();
        container.Register<IGreeter, CustomGreeter>();
        container.TryRegister<IGreeter, DefaultGreeter>();
        container.Compile();

        Assert.Equal("custom", container.Get<IGreeter>().Greet());
    }

    [Fact]
    public void Decorate_WrapsExistingService()
    {
        var container = new ContainerBuilder();
        container.Register<IGreeter, DefaultGreeter>();
        container.Decorate<IGreeter>((inner, _) => new UppercaseGreeterDecorator(inner));
        container.Compile();

        Assert.Equal("DEFAULT", container.Get<IGreeter>().Greet());
    }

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