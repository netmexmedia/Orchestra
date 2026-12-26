namespace Orchestra.Bundle.FrameworkBundle.DependencyInjection;

public static class FrameworkParameters
{
    public const string Alias = "framework";
    public const string KernelProjectDir = "kernel.project_dir";
    public const string KernelConfigDir = "kernel.config_dir";
    public const string KernelEnvironment = "kernel.environment";

    public const string DefaultLocale = "framework.default_locale";
    public const string TranslationsPath = "framework.translations_path";
    public const string AssetsPath = "framework.assets_path";

    public const string DefaultLocaleConfigKey = "default_locale";
    public const string TranslationsPathConfigKey = "translations_path";
    public const string AssetsPathConfigKey = "assets_path";

    public const string FallbackLocale = "en";
    public const string DefaultTranslationsDir = "translations";
    public const string DefaultAssetsDir = "assets";
    public const string DefaultConfigDir = "config";
    public const string DefaultEnvironment = "dev";
}