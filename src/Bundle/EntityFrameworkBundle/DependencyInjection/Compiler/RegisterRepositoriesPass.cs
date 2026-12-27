using System.Reflection;
using Orchestra.Bridge.EntityFrameworkCore;
using Orchestra.Bridge.EntityFrameworkCore.Attribute;
using Orchestra.Bridge.EntityFrameworkCore.Repository;
using Orchestra.Component.DependencyInjection;
using Orchestra.Component.DependencyInjection.Compiler;

namespace Orchestra.Bundle.EntityFrameworkBundle.DependencyInjection.Compiler;

public sealed class RegisterRepositoriesPass(params Assembly[] additionalAssemblies) : ICompilerPass
{
    public void Process(ContainerBuilder builder)
    {
        if (!builder.Has(typeof(OrchestraEntityManager)))
            return;

        var assemblies = ApplicationAssemblyResolver.GetApplicationAssemblies()
            .Concat(additionalAssemblies)
            .Distinct()
            .ToList();

        var customRepoMap = new Dictionary<Type, Type>();
        foreach (var type in assemblies.SelectMany(a => a.GetTypes())
                     .Where(t => t is { IsClass: true, IsAbstract: false }))
        {
            var repoBase = FindEntityRepositoryBase(type);
            if (repoBase is not null)
            {
                var entityType = repoBase.GetGenericArguments()[0];
                customRepoMap[entityType] = type;
            }
        }

        var entityTypes = assemblies
            .SelectMany(a => a.GetTypes())
            .Where(t => t is { IsClass: true, IsAbstract: false } && t.GetCustomAttribute<EntityAttribute>() is not null)
            .Distinct()
            .ToList();

        var registerMethod = typeof(ContainerBuilder)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance)
            .Single(m => m is { Name: nameof(ContainerBuilder.Register), IsGenericMethodDefinition: true } &&
                         m.GetGenericArguments().Length == 1 &&
                         m.GetParameters().Length == 1);

        foreach (var entityType in entityTypes)
        {
            var attr = entityType.GetCustomAttribute<EntityAttribute>()!;
            var repoType = attr.RepositoryClass
                           ?? (customRepoMap.TryGetValue(entityType, out var discovered) ? discovered : null)
                           ?? typeof(EntityRepository<>).MakeGenericType(entityType);

            if (!builder.Has(repoType))
            {
                registerMethod.MakeGenericMethod(repoType).Invoke(builder, [ServiceLifetime.Singleton]);
            }

            var repoInterface = typeof(IEntityRepository<>).MakeGenericType(entityType);
            if (!builder.Has(repoInterface))
            {
                builder.SetAlias(repoInterface, repoType);
            }
        }
    }

    private static Type? FindEntityRepositoryBase(Type type)
    {
        var current = type.BaseType;
        while (current is not null && current != typeof(object))
        {
            if (current.IsGenericType && current.GetGenericTypeDefinition() == typeof(EntityRepository<>))
                return current;

            current = current.BaseType;
        }

        return null;
    }
}
