using Orchestra.Bundle.FrameworkBundle;
using Orchestra.Bundle.MessengerBundle.DependencyInjection;
using Orchestra.Bundle.MessengerBundle.DependencyInjection.Compiler;
using Orchestra.Component.Config.Definition;
using Orchestra.Component.DependencyInjection;

namespace Orchestra.Bundle.MessengerBundle;

public sealed class MessengerBundle : IOrchestraBundle
{
    public string Alias => "messenger";

    public void Build(ContainerBuilder container, ConfigurationTree config)
    {
        new MessengerExtension().Load(config, container);

        container.AddCompilerPass(new RegisterMessageHandlersPass());
        container.AddCompilerPass(new RegisterScheduledTasksPass());
    }

    public void Boot(IOrchestraContainer container)
    {
    }
}