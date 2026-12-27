using Orchestra.Component.DependencyInjection;
using Orchestra.Component.DependencyInjection.Compiler;
using Orchestra.Contracts.Security;

namespace Orchestra.Bundle.SecurityBundle.DependencyInjection.Compiler;

public sealed class RegisterVotersPass : ICompilerPass
{
    public void Process(ContainerBuilder builder)
    {
        if (!builder.Has(typeof(List<IVoter>)))
            return;

        var target = builder.Get<List<IVoter>>();

        var voters = builder.Definitions.Values
            .Where(d => (d.HasTag(SecurityTags.Voter) || typeof(IVoter).IsAssignableFrom(d.ImplementationType)) &&
                        !d.ImplementationType.IsAbstract)
            .DistinctBy(d => d.ServiceType)
            .Select(d => (IVoter)builder.Get(d.ServiceType));

        foreach (var voter in voters)
        {
            if (!target.Contains(voter))
                target.Add(voter);
        }
    }
}