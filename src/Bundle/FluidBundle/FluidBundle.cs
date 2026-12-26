using Orchestra.Bundle.FluidBundle.DependencyInjection;
using Orchestra.Bundle.FrameworkBundle;
using Orchestra.Component.Config.Definition;
using Orchestra.Component.DependencyInjection;

namespace Orchestra.Bundle.FluidBundle;

public sealed class FluidBundle : IOrchestraBundle
{
    public string Alias => FluidParameters.Alias;

    public void Build(ContainerBuilder container, ConfigurationTree config)
    {
        new FluidExtension().Load(config, container);
    }

    public void Boot(IOrchestraContainer container)
    {
    }
}