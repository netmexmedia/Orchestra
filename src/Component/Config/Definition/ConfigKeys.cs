namespace Orchestra.Component.Config.Definition;

public static class ConfigKeys
{
    public const string PackagesDirectory = "packages";
    public const string BundlesFile = "bundles.yaml";
    public const string BundlesSection = "bundles";
    public const string ServicesFile = "services.yaml";
    public const string ServicesEnvFilePattern = "services_{0}.yaml";
    public const string YamlSearchPattern = "*.yaml";
    public const string EmbeddedConfigSegment = ".Resources.config.";

    public const string ParametersSection = "parameters";
    public const string ServicesSection = "services";

    public const string ServiceClass = "class";
    public const string ServiceAlias = "alias";
    public const string ServiceArguments = "arguments";
    public const string ServiceLifetime = "lifetime";
    public const string ServiceTags = "tags";
    public const string TagName = "name";

    public const string EnvPlaceholderPrefix = "%env(";
    public const string EnvPlaceholderSuffix = ")%";
    public const char AliasPrefix = '@';
}