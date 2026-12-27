using System.Reflection;
using Orchestra.Bridge.EntityFrameworkCore;
using Orchestra.Bridge.EntityFrameworkCore.Fixture;
using Orchestra.Bridge.EntityFrameworkCore.Migration;
using Orchestra.Component.DependencyInjection;
using Orchestra.Component.DependencyInjection.Compiler;

namespace Orchestra.Bundle.EntityFrameworkBundle.DependencyInjection.Compiler;

public sealed class RegisterEntityFrameworkToolsPass : ICompilerPass
{
    public void Process(ContainerBuilder builder)
    {
        if (!builder.Has(typeof(OrchestraEntityManager)))
            return;

        var appAssemblies = ApplicationAssemblyResolver.GetApplicationAssemblies();

        var migrationTypes = DiscoverImplementationTypes<IMigration>(appAssemblies);
        var fixtureTypes = DiscoverImplementationTypes<IFixture>(appAssemblies);

        var registerMethod = typeof(ContainerBuilder)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance)
            .Single(m => m is { Name: nameof(ContainerBuilder.Register), IsGenericMethodDefinition: true } &&
                         m.GetGenericArguments().Length == 1 &&
                         m.GetParameters().Length == 1);

        foreach (var type in migrationTypes.Concat(fixtureTypes))
        {
            if (!builder.Has(type))
                registerMethod.MakeGenericMethod(type).Invoke(builder, [ServiceLifetime.Singleton]);
        }

        if (!builder.Has(typeof(MigrationExecutor)))
        {
            builder.Register<MigrationExecutor>().Factory = c =>
            {
                var migrations = migrationTypes.Select(t => (IMigration)c.Get(t)).ToList();
                return new MigrationExecutor(c.Get<OrchestraEntityManager>(), migrations);
            };
        }

        if (!builder.Has(typeof(FixtureLoader)))
        {
            builder.Register<FixtureLoader>().Factory = c =>
            {
                var fixtures = fixtureTypes.Select(t => (IFixture)c.Get(t)).ToList();
                return new FixtureLoader(c.Get<OrchestraEntityManager>(), fixtures);
            };
        }
    }

    private static List<Type> DiscoverImplementationTypes<TContract>(IEnumerable<Assembly> assemblies)
        where TContract : class
        => assemblies
            .SelectMany(a => a.GetTypes())
            .Where(t => t is { IsClass: true, IsAbstract: false } && typeof(TContract).IsAssignableFrom(t))
            .Distinct()
            .ToList();
}
