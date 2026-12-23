using System.Reflection;
using Orchestra.Component.Config.Definition;
using Orchestra.Component.DependencyInjection;

namespace Orchestra.Bundle.FrameworkBundle;

public interface IOrchestraBundle
{
    string Alias => GetType().Name.Replace("Bundle", string.Empty, StringComparison.OrdinalIgnoreCase).ToLowerInvariant();
    Assembly? GetBundleAssembly() => GetType().Assembly;
    void Build(ContainerBuilder container, ConfigurationTree config) { }
    void Boot(IOrchestraContainer container) { }
}