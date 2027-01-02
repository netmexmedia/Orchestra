using Orchestra.Bridge.Fluid;
using Orchestra.Bridge.Fluid.EventListener;
using Orchestra.Bundle.FrameworkBundle.DependencyInjection;
using Orchestra.Component.Config.Definition;
using Orchestra.Component.DependencyInjection;
using Orchestra.Component.DependencyInjection.Compiler;
using Orchestra.Component.HttpFoundation;
using Orchestra.Component.HttpKernel;
using Orchestra.Component.Routing;
using Orchestra.Component.Routing.Generator;
using Orchestra.Component.Security.Core;
using Orchestra.Contracts.AssetMapper;
using Orchestra.Contracts.Security;
using Orchestra.Contracts.Translation;

namespace Orchestra.Bundle.FluidBundle.DependencyInjection;

public sealed class FluidExtension : BundleExtension
{
    public override string Alias => FluidParameters.Alias;

    public override void Load(ConfigurationTree config, ContainerBuilder container)
    {
        var projectDir = container.HasParameter(FluidParameters.KernelProjectDir)
            ? container.GetParameter(FluidParameters.KernelProjectDir)?.ToString() ?? Directory.GetCurrentDirectory()
            : Directory.GetCurrentDirectory();

        var configuredPath = config.GetString(FluidParameters.DefaultPathConfigKey) ?? FluidParameters.DefaultTemplatesDir;
        var fullTemplatesPath = Path.IsPathRooted(configuredPath)
            ? configuredPath
            : Path.Combine(projectDir, configuredPath);

        if (!container.HasParameter(FluidParameters.DefaultPath))
            container.SetParameter(FluidParameters.DefaultPath, fullTemplatesPath);

        var debug = container.HasParameter(FluidParameters.KernelDebug) &&
                    container.GetParameter(FluidParameters.KernelDebug) is bool isDebug &&
                    isDebug;

        var resolvedPath = container.GetParameter(FluidParameters.DefaultPath)?.ToString() ?? fullTemplatesPath;
        container.RegisterInstance(new FluidOptions(resolvedPath, debug));

        LoadEmbeddedServices(typeof(FluidBundle).Assembly, container);
        RegisterBundleCommands(typeof(FluidBundle).Assembly, container);

        if (container.Has(typeof(FluidRenderer)))
        {
            container.Definitions[typeof(FluidRenderer)].Factory = c =>
            {
                var urlGen = c.Has(typeof(UrlGenerator))
                    ? c.Get<UrlGenerator>()
                    : c.Has(typeof(RouteCollection))
                        ? new UrlGenerator(c.Get<RouteCollection>())
                        : null;

                var env = container.HasParameter("kernel.environment")
                    ? container.GetParameter("kernel.environment")?.ToString() ?? "dev"
                    : "dev";

                return new FluidRenderer(
                    resolvedPath,
                    c.Has(typeof(ITranslator)) ? c.Get<ITranslator>() : null,
                    c.Has(typeof(IAssetMapper)) ? c.Get<IAssetMapper>() : null,
                    urlGen,
                    c.Has(typeof(ICsrfTokenManager)) ? c.Get<ICsrfTokenManager>() : null,
                    c.Has(typeof(SecurityContext)) ? c.Get<SecurityContext>() : null,
                    c.Has(typeof(RequestStack)) ? c.Get<RequestStack>() : null,
                    env);
            };
        }

        if (!container.Has(typeof(FluidTemplateListener)))
        {
            var listenerDef = container.Register<FluidTemplateListener>();
            listenerDef.Factory = c => new FluidTemplateListener(c.Get<FluidRenderer>(), debug);
            listenerDef.AddTag(ServiceTagNames.EventSubscriber);
        }
    }
}
