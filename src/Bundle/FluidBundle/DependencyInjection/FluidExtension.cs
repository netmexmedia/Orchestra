using Orchestra.Bundle.FrameworkBundle.DependencyInjection;
using Orchestra.Component.Config.Definition;
using Orchestra.Component.DependencyInjection;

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

        container.RegisterInstance(new FluidOptions(
            container.GetParameter(FluidParameters.DefaultPath)?.ToString() ?? fullTemplatesPath,
            debug));


        LoadEmbeddedServices(typeof(FluidBundle).Assembly, container);
        RegisterBundleCommands(typeof(FluidBundle).Assembly, container);
        
        if (!container.Has(typeof(Orchestra.Bridge.Fluid.FluidTemplateListener)))
        {
            var listenerDef = container.Register<Orchestra.Bridge.Fluid.FluidTemplateListener>();
            listenerDef.AddTag(Orchestra.Component.DependencyInjection.Compiler.ServiceTagNames.EventSubscriber);
        }
    }
}