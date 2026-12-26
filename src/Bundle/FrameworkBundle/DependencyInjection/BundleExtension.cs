using System.Reflection;
using Orchestra.Component.Config.Definition;
using Orchestra.Component.Config.Loader;
using Orchestra.Component.Console.Attribute;
using Orchestra.Component.DependencyInjection;

namespace Orchestra.Bundle.FrameworkBundle.DependencyInjection;

public abstract class BundleExtension
{
    public abstract string Alias { get; }

    public abstract void Load(ConfigurationTree config, ContainerBuilder container);

    protected void LoadEmbeddedServices(Assembly bundleAssembly, ContainerBuilder container)
    {
        var yamlLoader = new YamlServiceLoader(new YamlDotNetFileParser(), new AppDomainTypeResolver());
        yamlLoader.LoadEmbeddedResources(bundleAssembly, container);
    }

    protected void RegisterBundleCommands(Assembly bundleAssembly, ContainerBuilder container)
    {
        container.ScanAssembly(
            bundleAssembly,
            t => t.GetCustomAttribute<AsCommandAttribute>() is not null);
    }

    protected static string? ResolveParameter(ConfigurationTree config, string configKey, string envVarName, string? defaultValue = null)
    {
        var value = config.GetString(configKey) ?? Environment.GetEnvironmentVariable(envVarName);
        return string.IsNullOrWhiteSpace(value) ? defaultValue : value;
    }
}