using Orchestra.Component.DependencyInjection;
using Orchestra.Component.DependencyInjection.Compiler;
using Orchestra.Component.EventDispatcher;
using Orchestra.Contracts.EventDispatcher;

namespace Orchestra.Bundle.FrameworkBundle.DependencyInjection.Compiler;

public sealed class RegisterSubscribersPass : ICompilerPass
{
    public void Process(ContainerBuilder builder)
    {
        if (!builder.Has(typeof(IEventDispatcher)))
            return;

        var dispatcher = (EventDispatcher)builder.Get<IEventDispatcher>();

        var subscribers = builder.Definitions.Values
            .Where(d => d.HasTag(ServiceTagNames.EventSubscriber) && typeof(IEventSubscriber).IsAssignableFrom(d.ImplementationType))
            .Select(d => (IEventSubscriber)builder.Get(d.ServiceType))
            .ToList();

        foreach (var subscriber in subscribers)
            dispatcher.AddSubscriber(subscriber);
    }
}