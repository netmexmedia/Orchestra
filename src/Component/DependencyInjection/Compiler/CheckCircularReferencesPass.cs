using System.Collections.Immutable;
using Orchestra.Component.DependencyInjection.Exception;

namespace Orchestra.Component.DependencyInjection.Compiler;

public sealed class CheckCircularReferencesPass : ICompilerPass
{
    public void Process(ContainerBuilder builder)
    {
        var fullyChecked = new HashSet<Type>();

        foreach (var def in builder.Definitions.Values)
        {
            if (fullyChecked.Contains(def.ServiceType))
                continue;

            CheckNode(builder, def, ImmutableList<Type>.Empty, fullyChecked);
        }
    }

    private static void CheckNode(
        ContainerBuilder builder,
        ServiceDefinition def,
        ImmutableList<Type> chain,
        HashSet<Type> fullyChecked)
    {
        var existingIndex = chain.IndexOf(def.ServiceType);
        if (existingIndex >= 0)
        {
            var cycle = chain.Skip(existingIndex).Append(def.ServiceType).ToList();
            throw new ServiceCircularReferenceException(def.ServiceType, cycle);
        }

        if (fullyChecked.Contains(def.ServiceType))
            return;

        if (def.Factory is not null || def.Instance is not null)
        {
            fullyChecked.Add(def.ServiceType);
            return;
        }

        var nextChain = chain.Add(def.ServiceType);
        foreach (var depType in builder.GetDirectConstructorDependencies(def)
                     .Concat(builder.GetDecoratorDependencies(def.ServiceType)))
        {
            if (builder.Definitions.TryGetValue(depType, out var depDef))
            {
                CheckNode(builder, depDef, nextChain, fullyChecked);
            }
        }

        fullyChecked.Add(def.ServiceType);
    }
}