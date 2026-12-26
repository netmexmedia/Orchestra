namespace Orchestra.Bundle.MakerBundle.DependencyInjection;

public static class MakerParameters
{
    public const string Alias = "maker";
    public const string KernelProjectDir = "kernel.project_dir";

    public const string RootNamespace = "maker.root_namespace";
    public const string SrcDir = "maker.src_dir";
    public const string TemplatesDir = "maker.templates_dir";
    public const string MigrationsDir = "maker.migrations_dir";

    public const string RootNamespaceConfigKey = "root_namespace";
    public const string SrcDirConfigKey = "src_dir";
    public const string TemplatesDirConfigKey = "templates_dir";
    public const string MigrationsDirConfigKey = "migrations_dir";

    public const string DefaultRootNamespace = "App";
    public const string DefaultTemplatesDir = "templates";
}