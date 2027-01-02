using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Orchestra.Bridge.EntityFrameworkCore;
using Orchestra.Bridge.EntityFrameworkCore.Fixture;
using Orchestra.Bridge.EntityFrameworkCore.Migration;
using Orchestra.Bridge.EntityFrameworkCore.Profiling;
using Orchestra.Bundle.FrameworkBundle.DependencyInjection;
using Orchestra.Component.Config.Definition;
using Orchestra.Component.DependencyInjection;

namespace Orchestra.Bundle.EntityFrameworkBundle.DependencyInjection;

public sealed class EntityFrameworkExtension : BundleExtension
{
    public override string Alias => EntityFrameworkParameters.Alias;

    public override void Load(ConfigurationTree config, ContainerBuilder container)
    {
        LoadEmbeddedServices(typeof(EntityFrameworkBundle).Assembly, container);

        var projectDir = container.HasParameter(EntityFrameworkParameters.KernelProjectDir)
            ? container.GetParameter(EntityFrameworkParameters.KernelProjectDir)?.ToString() ?? Directory.GetCurrentDirectory()
            : Directory.GetCurrentDirectory();

        var dbalUrl = config.GetSection(EntityFrameworkParameters.DbalSection).GetString(EntityFrameworkParameters.UrlKey)
                      ?? Environment.GetEnvironmentVariable(EntityFrameworkParameters.DatabaseUrlEnvVar)
                      ?? EntityFrameworkParameters.DefaultDatabaseUrl;

        var connectionString = NormalizeSqliteConnectionString(dbalUrl, projectDir);
        container.SetParameter(EntityFrameworkParameters.ConnectionString, connectionString);

        var queryLogger = new InMemoryDbQueryLogger();
        container.TryRegisterInstance<IDbQueryLogger>(queryLogger);
        container.TryRegisterInstance(queryLogger);
        container.TryRegisterInstance(new OrchestraDbCommandInterceptor(queryLogger));

        RegisterEntityManager(container, connectionString);
        RegisterTools(container);
        container.ScanAssembly(typeof(OrchestraEntityManager).Assembly);
        RegisterBundleCommands(typeof(EntityFrameworkBundle).Assembly, container);
        RegisterBundleCommands(typeof(OrchestraEntityManager).Assembly, container);
    }

    private static void RegisterEntityManager(ContainerBuilder container, string connectionString)
    {
        if (!container.Has(typeof(OrchestraEntityManager)))
        {
            container.Register<OrchestraEntityManager>().Factory = c =>
            {
                var optionsBuilder = new DbContextOptionsBuilder<OrchestraEntityManager>()
                    .UseSqlite(connectionString);

                if (c.Has(typeof(OrchestraDbCommandInterceptor)))
                {
                    optionsBuilder.AddInterceptors(c.Get<OrchestraDbCommandInterceptor>());
                }

                var appAssembly = ApplicationAssemblyResolver.GetApplicationAssemblies().FirstOrDefault()
                                  ?? Assembly.GetEntryAssembly()
                                  ?? Assembly.GetExecutingAssembly();

                return new OrchestraEntityManager(optionsBuilder.Options, appAssembly);
            };
        }

        if (!container.Has(typeof(DbContext)))
            container.SetAlias(typeof(DbContext), typeof(OrchestraEntityManager));
    }

    private static void RegisterTools(ContainerBuilder container)
    {
        if (!container.Has(typeof(MigrationExecutor)))
        {
            container.Register<MigrationExecutor>().Factory = c =>
            {
                var migrations = container.Definitions.Values
                    .Where(d => typeof(IMigration).IsAssignableFrom(d.ImplementationType) &&
                                !d.ImplementationType.IsAbstract)
                    .DistinctBy(d => d.ServiceType)
                    .Select(d => (IMigration)c.Get(d.ServiceType))
                    .ToList();

                return new MigrationExecutor(c.Get<OrchestraEntityManager>(), migrations);
            };
        }

        if (!container.Has(typeof(FixtureLoader)))
        {
            container.Register<FixtureLoader>().Factory = c =>
            {
                var fixtures = container.Definitions.Values
                    .Where(d => typeof(IFixture).IsAssignableFrom(d.ImplementationType) &&
                                !d.ImplementationType.IsAbstract)
                    .DistinctBy(d => d.ServiceType)
                    .Select(d => (IFixture)c.Get(d.ServiceType))
                    .ToList();

                return new FixtureLoader(c.Get<OrchestraEntityManager>(), fixtures);
            };
        }
    }

    private static string NormalizeSqliteConnectionString(string url, string projectDir)
    {
        if (!url.StartsWith(EntityFrameworkParameters.SqliteScheme, StringComparison.OrdinalIgnoreCase))
            return url;

        var relativePath = url[EntityFrameworkParameters.SqliteScheme.Length..];
        var fullPath = Path.IsPathRooted(relativePath)
            ? relativePath
            : Path.Combine(projectDir, relativePath.Replace('/', Path.DirectorySeparatorChar));

        var dir = Path.GetDirectoryName(fullPath);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);

        return $"Data Source={fullPath}";
    }
}
