using Orchestra.Bundle.FluidBundle.DependencyInjection;
using Orchestra.Bundle.FrameworkBundle;
using Orchestra.Component.Config.Definition;
using Orchestra.Component.DependencyInjection;
using Orchestra.Contracts.Config;

namespace Orchestra.Bundle.FluidBundle;

public sealed class FluidBundle : IOrchestraBundle, IConfiguration
{
    public string Alias => FluidParameters.Alias;

    public ITreeBuilder GetConfigTreeBuilder()
        => new FluidConfiguration().GetConfigTreeBuilder();

    public void Build(ContainerBuilder container, ConfigurationTree config)
    {
        new FluidExtension().Load(config, container);
    }

    public void Boot(IOrchestraContainer container)
    {
    }
}