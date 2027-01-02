using Orchestra.Component.AssetMapper.Controller;
using Orchestra.Component.Broadcast;
using Orchestra.Component.Broadcast.Hub;
using Orchestra.Component.Config.Definition;
using Orchestra.Component.Console;
using Orchestra.Component.DependencyInjection;
using Orchestra.Component.DependencyInjection.Compiler;
using Orchestra.Component.HttpFoundation;
using Orchestra.Component.HttpKernel;
using Orchestra.Component.HttpKernel.EventListener;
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

        var corsSection = config.GetSection("cors");
        if (corsSection.GetBool("enabled"))
        {
            var origins = corsSection.GetStringList("allowed_origins");
            var methods = corsSection.GetStringList("allowed_methods");
            var headers = corsSection.GetStringList("allowed_headers");
            var exposed = corsSection.GetStringList("exposed_headers");

            var corsOptions = new CorsOptions
            {
                AllowedOrigins = origins.Count > 0 ? origins : ["*"],
                AllowedMethods = methods.Count > 0 ? methods : [HttpMethods.Get, HttpMethods.Post, HttpMethods.Put, HttpMethods.Patch, HttpMethods.Delete, HttpMethods.Options],
                AllowedHeaders = headers.Count > 0 ? headers : [HttpHeaders.ContentType, HttpHeaders.Authorization, HttpHeaders.XRequestedWith, HttpKernelHeaders.ApiToken],
                ExposedHeaders = exposed,
                AllowCredentials = corsSection.GetBool("allow_credentials"),
                MaxAge = corsSection.GetInt("max_age", 3600),
                PathPrefix = corsSection.GetString("path_prefix")
            };

            container.RegisterInstance(corsOptions);
            container.Register<CorsListener>()
                .AddTag(ServiceTagNames.EventSubscriber);
        }

        LoadEmbeddedServices(typeof(FrameworkBundle).Assembly, container);
        RegisterBundleCommands(typeof(FrameworkBundle).Assembly, container);
        container.TryRegister<ConsoleApplication>();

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
