using System.Reflection;
using Orchestra.Bridge.EntityFrameworkCore;
using Orchestra.Bundle.FrameworkBundle;
using Orchestra.Component.Config.Definition;
using Orchestra.Component.Console;
using Orchestra.Component.DependencyInjection;
using Orchestra.Contracts.Service;

namespace Orchestra.Bundle.DoctrineBundle;

public sealed class DoctrineBundle : IOrchestraBundle
{
    public string Alias => "doctrine";

    public void Build(ContainerBuilder container, ConfigurationTree config)
    {
        container.ScanAssembly(
            typeof(OrchestraEntityManager).Assembly,
            t => t.GetCustomAttribute<AsCommandAttribute>() is not null);

        if (!container.Has(typeof(OrchestraEntityManager)))
            return;

        var em = container.Get<OrchestraEntityManager>();

        var migrations = container.Definitions.Values
            .Where(d => typeof(IMigration).IsAssignableFrom(d.ImplementationType))
            .Select(d => (IMigration)container.Get(d.ServiceType))
            .ToList();

        var fixtures = container.Definitions.Values
            .Where(d => typeof(IFixture).IsAssignableFrom(d.ImplementationType))
            .Select(d => (IFixture)container.Get(d.ServiceType))
            .ToList();

        container.TryRegisterInstance(new MigrationExecutor(em, migrations));
        container.TryRegisterInstance(new FixtureLoader(em, fixtures));
    }
}