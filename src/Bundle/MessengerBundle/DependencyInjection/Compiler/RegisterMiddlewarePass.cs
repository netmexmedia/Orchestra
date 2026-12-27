using Orchestra.Component.DependencyInjection;
using Orchestra.Component.DependencyInjection.Compiler;
using Orchestra.Component.Messenger;
using Orchestra.Contracts.Messenger;

namespace Orchestra.Bundle.MessengerBundle.DependencyInjection.Compiler;

public sealed class RegisterMiddlewarePass : ICompilerPass
{
    public void Process(ContainerBuilder builder)
    {
        if (!builder.Has(typeof(MessageBus)))
            return;

        var bus = builder.Get<MessageBus>();

        var middlewares = builder.Definitions.Values
            .Where(d => (d.HasTag(MessengerTags.Middleware) || typeof(IMiddleware).IsAssignableFrom(d.ImplementationType)) &&
                        !d.ImplementationType.IsAbstract)
            .OrderByDescending(d =>
            {
                var tag = d.Tags.FirstOrDefault(t => t.Name == MessengerTags.Middleware);
                return tag is not null && tag.Attributes.TryGetValue(ServiceTagAttributes.Priority, out var p)
                    ? Convert.ToInt32(p)
                    : 0;
            })
            .DistinctBy(d => d.ServiceType)
            .Select(d => (IMiddleware)builder.Get(d.ServiceType));

        foreach (var middleware in middlewares)
        {
            bus.AddMiddleware(middleware);
        }
    }
}