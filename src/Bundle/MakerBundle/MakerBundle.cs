using Orchestra.Bundle.FrameworkBundle;
using Orchestra.Bundle.MakerBundle.DependencyInjection;
using Orchestra.Component.Config.Definition;
using Orchestra.Component.DependencyInjection;
using Orchestra.Contracts.Config;

namespace Orchestra.Bundle.MakerBundle;

public sealed class MakerBundle : IOrchestraBundle, IConfiguration
{
    public string Alias => MakerParameters.Alias;

    public ITreeBuilder GetConfigTreeBuilder()
        => new MakerConfiguration().GetConfigTreeBuilder();

    public void Build(ContainerBuilder container, ConfigurationTree config)
    {
        new MakerExtension().Load(config, container);
    }

    public void Boot(IOrchestraContainer container)
    {
    }
}