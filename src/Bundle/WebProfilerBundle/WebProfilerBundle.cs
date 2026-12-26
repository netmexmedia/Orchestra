using Orchestra.Bundle.FrameworkBundle;
using Orchestra.Bundle.WebProfilerBundle.DependencyInjection;
using Orchestra.Component.Config.Definition;
using Orchestra.Component.DependencyInjection;

namespace Orchestra.Bundle.WebProfilerBundle;

public sealed class WebProfilerBundle : IOrchestraBundle
{
    public string Alias => WebProfilerParameters.Alias;

    public void Build(ContainerBuilder container, ConfigurationTree config)
    {
        new WebProfilerExtension().Load(config, container);
    }

    public void Boot(IOrchestraContainer container)
    {
    }
}