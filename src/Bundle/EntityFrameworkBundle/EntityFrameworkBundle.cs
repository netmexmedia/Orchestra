using Orchestra.Bundle.EntityFrameworkBundle.DependencyInjection;
using Orchestra.Bundle.EntityFrameworkBundle.DependencyInjection.Compiler;
using Orchestra.Bundle.FrameworkBundle;
using Orchestra.Component.Config.Definition;
using Orchestra.Component.DependencyInjection;

namespace Orchestra.Bundle.EntityFrameworkBundle;

public sealed class EntityFrameworkBundle : IOrchestraBundle
{
    public string Alias => EntityFrameworkParameters.Alias;

    public void Build(ContainerBuilder container, ConfigurationTree config)
    {
        new EntityFrameworkExtension().Load(config, container);
        container.AddCompilerPass(new RegisterEntityFrameworkToolsPass());
    }

    public void Boot(IOrchestraContainer container)
    {
    }
}