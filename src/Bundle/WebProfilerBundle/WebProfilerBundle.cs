using Orchestra.Bundle.FrameworkBundle;
using Orchestra.Component.DependencyInjection;
using Orchestra.Component.EventDispatcher;
using Orchestra.Contracts.EventDispatcher;

namespace Orchestra.Bundle.WebProfilerBundle;

public class WebProfilerBundle : IOrchestraBundle
{
    public void Build(ContainerBuilder container)
    {
        container.Register<ProfilerStorage>();
    }

    public void Boot(IOrchestraContainer container)
    {
        var dispatcher = (EventDispatcher)container.Get<IEventDispatcher>();
        var listener = container.Get<WebProfilerListener>();
        dispatcher.AddSubscriber(listener);
    }
}