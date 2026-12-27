using Orchestra.Bundle.FrameworkBundle.DependencyInjection;
using Orchestra.Bundle.FrameworkBundle.DependencyInjection.Compiler;
using Orchestra.Bundle.FrameworkBundle.EventListener;
using Orchestra.Component.Config.Definition;
using Orchestra.Component.DependencyInjection;
using Orchestra.Component.EventDispatcher;
using Orchestra.Component.HttpKernel.Event;
using Orchestra.Contracts.Config;
using Orchestra.Contracts.EventDispatcher;
using Orchestra.Contracts.Translation;

namespace Orchestra.Bundle.FrameworkBundle;

public sealed class FrameworkBundle : IOrchestraBundle, IConfiguration
{
    public string Alias => FrameworkParameters.Alias;

    public ITreeBuilder GetConfigTreeBuilder()
        => new FrameworkConfiguration().GetConfigTreeBuilder();

    public void Build(ContainerBuilder container, ConfigurationTree config)
    {
        new FrameworkExtension().Load(config, container);

        container.AddCompilerPass(new RegisterRoutesPass());
        container.AddCompilerPass(new RegisterArgumentResolversPass());
        container.AddCompilerPass(new RegisterSubscribersPass());
        container.AddCompilerPass(new RegisterListenersPass());
        container.AddCompilerPass(new RegisterCommandsPass());
    }

    public void Boot(IOrchestraContainer container)
    {
        var dispatcher = (EventDispatcher)container.Get<IEventDispatcher>();
        var controllerContextListener = new ControllerContextListener(container);
        var localeListener = new LocaleListener(container.Get<ITranslator>());

        dispatcher.AddListener<ControllerEvent>(controllerContextListener.OnKernelController, priority: 100);
        dispatcher.AddListener<RequestEvent>(localeListener.OnKernelRequest, priority: 64);
    }
}