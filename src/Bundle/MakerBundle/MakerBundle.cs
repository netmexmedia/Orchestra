using Orchestra.Bundle.FrameworkBundle;
using Orchestra.Bundle.MakerBundle.DependencyInjection;
using Orchestra.Component.Config.Definition;
using Orchestra.Component.DependencyInjection;

namespace Orchestra.Bundle.MakerBundle;

public sealed class MakerBundle : IOrchestraBundle
{
    public string Alias => MakerParameters.Alias;

    public void Build(ContainerBuilder container, ConfigurationTree config)
    {
        new MakerExtension().Load(config, container);
    }

    public void Boot(IOrchestraContainer container)
    {
    }
}