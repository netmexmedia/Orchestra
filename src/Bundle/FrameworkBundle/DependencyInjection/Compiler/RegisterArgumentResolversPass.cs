using Orchestra.Component.DependencyInjection;
using Orchestra.Component.DependencyInjection.Compiler;
using Orchestra.Component.HttpKernel.Controller.ArgumentResolver;

namespace Orchestra.Bundle.FrameworkBundle.DependencyInjection.Compiler;

public sealed class RegisterArgumentResolversPass : ICompilerPass
{
    public void Process(ContainerBuilder builder)
    {
        var resolvers = builder.Definitions.Values
            .Where(d => d.HasTag(ServiceTagNames.ArgumentValueResolver) && typeof(IArgumentValueResolver).IsAssignableFrom(d.ImplementationType))
            .OrderByDescending(d =>
            {
                var tag = d.Tags.First(t => t.Name == ServiceTagNames.ArgumentValueResolver);
                return tag.Attributes.TryGetValue(ServiceTagAttributes.Priority, out var p) ? Convert.ToInt32(p) : 0;
            })
            .Select(d => (IArgumentValueResolver)builder.Get(d.ServiceType))
            .ToList();

        builder.TryRegisterInstance(new ArgumentResolver(resolvers));
    }
}