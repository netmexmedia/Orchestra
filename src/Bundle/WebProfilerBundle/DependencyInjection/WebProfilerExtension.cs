using System.Reflection;
using Orchestra.Bundle.FrameworkBundle.DependencyInjection;
using Orchestra.Component.Config.Definition;
using Orchestra.Component.DependencyInjection;
using Orchestra.Contracts.Service;

namespace Orchestra.Bundle.WebProfilerBundle.DependencyInjection;

public sealed class WebProfilerExtension : BundleExtension
{
    public override string Alias => WebProfilerParameters.Alias;

    public override void Load(ConfigurationTree config, ContainerBuilder container)
    {
        var toolbarEnabled = config.GetBool(WebProfilerParameters.ToolbarConfigKey, WebProfilerParameters.DefaultToolbarEnabled);
        var maxProfiles = config.GetInt(WebProfilerParameters.MaxProfilesConfigKey, WebProfilerParameters.DefaultMaxProfiles);

        container.SetParameter(WebProfilerParameters.Toolbar, toolbarEnabled);
        container.SetParameter(WebProfilerParameters.MaxProfiles, maxProfiles);

        if (!toolbarEnabled)
            return;

        LoadEmbeddedServices(typeof(WebProfilerBundle).Assembly, container);
        RegisterBundleCommands(typeof(WebProfilerBundle).Assembly, container);

        container.ScanAssembly(
            typeof(WebProfilerBundle).Assembly,
            t => t.GetCustomAttribute<AsControllerAttribute>() is not null);
    }
}