using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Orchestra.Bridge.EntityFrameworkCore;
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

        RegisterEntityManager(container, connectionString);
        RegisterBundleCommands(typeof(EntityFrameworkBundle).Assembly, container);
    }

    private static void RegisterEntityManager(ContainerBuilder container, string connectionString)
    {
        if (!container.Has(typeof(OrchestraEntityManager)))
        {
            container.Register<OrchestraEntityManager>().Factory = _ =>
            {
                var options = new DbContextOptionsBuilder<OrchestraEntityManager>()
                    .UseSqlite(connectionString)
                    .Options;

                var appAssembly = ApplicationAssemblyResolver.GetApplicationAssemblies().FirstOrDefault()
                                  ?? Assembly.GetEntryAssembly()
                                  ?? Assembly.GetExecutingAssembly();

                return new OrchestraEntityManager(options, appAssembly);
            };
        }

        if (!container.Has(typeof(DbContext)))
            container.SetAlias(typeof(DbContext), typeof(OrchestraEntityManager));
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
