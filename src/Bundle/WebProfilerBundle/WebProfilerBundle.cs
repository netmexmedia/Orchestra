using Orchestra.Bundle.FrameworkBundle;
using Orchestra.Bundle.WebProfilerBundle.DependencyInjection;
using Orchestra.Component.Config.Definition;
using Orchestra.Component.DependencyInjection;
using Orchestra.Contracts.Config;

namespace Orchestra.Bundle.WebProfilerBundle;

public sealed class WebProfilerBundle : IOrchestraBundle, IConfiguration
{
    public string Alias => WebProfilerParameters.Alias;

    public ITreeBuilder GetConfigTreeBuilder()
        => new WebProfilerConfiguration().GetConfigTreeBuilder();

    public void Build(ContainerBuilder container, ConfigurationTree config)
    {
        new WebProfilerExtension().Load(config, container);
    }

    public void Boot(IOrchestraContainer container)
    {
    }
}