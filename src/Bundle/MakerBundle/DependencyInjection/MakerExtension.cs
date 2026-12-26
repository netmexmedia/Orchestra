using System.Reflection;
using Orchestra.Bundle.FrameworkBundle.DependencyInjection;
using Orchestra.Component.Config.Definition;
using Orchestra.Component.DependencyInjection;

namespace Orchestra.Bundle.MakerBundle.DependencyInjection;

public sealed class MakerExtension : BundleExtension
{
    public override string Alias => MakerParameters.Alias;

    public override void Load(ConfigurationTree config, ContainerBuilder container)
    {
        var projectDir = container.HasParameter(MakerParameters.KernelProjectDir)
            ? container.GetParameter(MakerParameters.KernelProjectDir)?.ToString() ?? Directory.GetCurrentDirectory()
            : Directory.GetCurrentDirectory();

        var rootNamespace = config.GetString(MakerParameters.RootNamespaceConfigKey)
                            ?? Assembly.GetEntryAssembly()?.GetName().Name
                            ?? MakerParameters.DefaultRootNamespace;

        var srcDir = config.GetString(MakerParameters.SrcDirConfigKey)
                     ?? (Directory.Exists(Path.Combine(projectDir, "src")) ? "src" : ".");
        var templatesDir = config.GetString(MakerParameters.TemplatesDirConfigKey)
                           ?? MakerParameters.DefaultTemplatesDir;
        var migrationsDir = config.GetString(MakerParameters.MigrationsDirConfigKey)
                            ?? (Directory.Exists(Path.Combine(projectDir, "migrations")) ? "migrations" : "Migrations");

        var fullSrcDir = Path.Combine(projectDir, srcDir);
        var fullTemplatesDir = Path.Combine(projectDir, templatesDir);
        var fullMigrationsDir = Path.Combine(projectDir, migrationsDir);

        container.SetParameter(MakerParameters.RootNamespace, rootNamespace);
        container.SetParameter(MakerParameters.SrcDir, fullSrcDir);
        container.SetParameter(MakerParameters.TemplatesDir, fullTemplatesDir);
        container.SetParameter(MakerParameters.MigrationsDir, fullMigrationsDir);

        container.TryRegisterInstance(new MakerOptions(
            rootNamespace,
            fullSrcDir,
            fullTemplatesDir,
            fullMigrationsDir));

        LoadEmbeddedServices(typeof(MakerBundle).Assembly, container);
        RegisterBundleCommands(typeof(MakerBundle).Assembly, container);
    }
}
