using Orchestra.Component.DependencyInjection;
using Orchestra.Component.DependencyInjection.Compiler;
using Orchestra.Component.Security.Authentication;

namespace Orchestra.Bundle.SecurityBundle.DependencyInjection.Compiler;

public sealed class RegisterAuthenticatorsPass : ICompilerPass
{
    public void Process(ContainerBuilder builder)
    {
        if (!builder.Has(typeof(List<IAuthenticator>)))
            return;

        var target = builder.Get<List<IAuthenticator>>();

        var authenticators = builder.Definitions.Values
            .Where(d => typeof(IAuthenticator).IsAssignableFrom(d.ImplementationType) &&
                        !d.ImplementationType.IsAbstract)
            .DistinctBy(d => d.ServiceType)
            .Select(d => (IAuthenticator)builder.Get(d.ServiceType));

        foreach (var authenticator in authenticators)
        {
            if (!target.Contains(authenticator))
                target.Add(authenticator);
        }
    }
}