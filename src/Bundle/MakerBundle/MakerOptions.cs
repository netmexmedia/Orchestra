namespace Orchestra.Bundle.MakerBundle;

public sealed class MakerOptions(
    string rootNamespace,
    string srcDirectory,
    string templatesDirectory,
    string migrationsDirectory)
{
    public string RootNamespace { get; } = rootNamespace;
    public string SrcDirectory { get; } = srcDirectory;
    public string TemplatesDirectory { get; } = templatesDirectory;
    public string MigrationsDirectory { get; } = migrationsDirectory;
}