using Orchestra.Component.AssetMapper.Controller;
using Orchestra.Component.Broadcast;
using Orchestra.Component.Config.Definition;
using Orchestra.Component.DependencyInjection;
using Orchestra.Component.Webhook.Controller;

namespace Orchestra.Bundle.FrameworkBundle.DependencyInjection;

public sealed class FrameworkExtension : BundleExtension
{
    public override string Alias => FrameworkParameters.Alias;

    public override void Load(ConfigurationTree config, ContainerBuilder container)
    {
        var projectDir = container.GetParameter(FrameworkParameters.KernelProjectDir)?.ToString()
                         ?? Directory.GetCurrentDirectory();

        SetDefaultParameter(
            container,
            FrameworkParameters.DefaultLocale,
            config.GetString(FrameworkParameters.DefaultLocaleConfigKey) ?? FrameworkParameters.FallbackLocale);

        SetDefaultParameter(
            container,
            FrameworkParameters.TranslationsPath,
            Path.Combine(projectDir, config.GetString(FrameworkParameters.TranslationsPathConfigKey) ?? FrameworkParameters.DefaultTranslationsDir));

        SetDefaultParameter(
            container,
            FrameworkParameters.AssetsPath,
            Path.Combine(projectDir, config.GetString(FrameworkParameters.AssetsPathConfigKey) ?? FrameworkParameters.DefaultAssetsDir));

        LoadEmbeddedServices(typeof(FrameworkBundle).Assembly, container);
        RegisterBundleCommands(typeof(FrameworkBundle).Assembly, container);

        container.ScanAssembly(typeof(InMemoryHub).Assembly);
        container.ScanAssembly(typeof(WebhookController).Assembly);
        container.ScanAssembly(typeof(AssetController).Assembly);
    }

    private static void SetDefaultParameter(ContainerBuilder container, string name, object? value)
    {
        if (!container.HasParameter(name))
            container.SetParameter(name, value);
    }
}