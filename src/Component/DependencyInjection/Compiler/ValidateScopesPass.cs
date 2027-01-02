using Orchestra.Component.DependencyInjection.Exception;

namespace Orchestra.Component.DependencyInjection.Compiler;

public sealed class ValidateScopesPass : ICompilerPass
{
    public void Process(ContainerBuilder builder)
    {
        foreach (var def in builder.Definitions.Values)
        {
            if (def.Lifetime != ServiceLifetime.Singleton)
                continue;

            var visited = new HashSet<Type>();
            ValidateDependencies(builder, def.ServiceType, def, visited);
        }
    }

    private static void ValidateDependencies(
        ContainerBuilder builder,
        Type rootSingletonType,
        ServiceDefinition current,
        HashSet<Type> visited)
    {
        if (!visited.Add(current.ServiceType))
            return;

        if (current.Factory is not null || current.Instance is not null)
            return;

        foreach (var depType in builder.GetDirectConstructorDependencies(current)
                     .Concat(builder.GetDecoratorDependencies(current.ServiceType)))
        {
            if (!builder.Definitions.TryGetValue(depType, out var depDef))
                continue;

            if (depDef.Lifetime == ServiceLifetime.Scoped)
            {
                throw new CaptiveDependencyException(rootSingletonType, depType);
            }

            ValidateDependencies(builder, rootSingletonType, depDef, visited);
        }
    }
}