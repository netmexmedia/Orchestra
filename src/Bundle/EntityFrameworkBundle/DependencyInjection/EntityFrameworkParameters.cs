namespace Orchestra.Bundle.EntityFrameworkBundle.DependencyInjection;

public static class EntityFrameworkParameters
{
    public const string Alias = "entity_framework";
    public const string KernelProjectDir = "kernel.project_dir";

    public const string DbalSection = "dbal";
    public const string UrlKey = "url";
    public const string DatabaseUrlEnvVar = "DATABASE_URL";
    public const string DefaultDatabaseUrl = "sqlite:///var/data.db";
    public const string SqliteScheme = "sqlite:///";

    public const string ConnectionString = "entity_framework.dbal.connection_string";
}