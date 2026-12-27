using System.Reflection;
using Orchestra.Bridge.EntityFrameworkCore.Profiling;
using Orchestra.Bundle.FrameworkBundle.DependencyInjection;
using Orchestra.Bundle.WebProfilerBundle.Collector;
using Orchestra.Bundle.WebProfilerBundle.EventListener;
using Orchestra.Bundle.WebProfilerBundle.Profiler;
using Orchestra.Component.Config.Definition;
using Orchestra.Component.DependencyInjection;
using Orchestra.Component.DependencyInjection.Compiler;
using Orchestra.Component.Security.Core;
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

        container.RegisterForAutoconfiguration<IDataCollector>().AddTag(WebProfilerTags.DataCollector);

        LoadEmbeddedServices(typeof(WebProfilerBundle).Assembly, container);
        RegisterBundleCommands(typeof(WebProfilerBundle).Assembly, container);

        container.TryRegister<ProfilerPageRenderer>();

        container.Register<RequestCollector>().AddTag(WebProfilerTags.DataCollector);
        container.Register<SecurityCollector>(c => new SecurityCollector(
                c.Has(typeof(SecurityContext)) ? c.Get<SecurityContext>() : null,
                c.Has(typeof(RoleHierarchy)) ? c.Get<RoleHierarchy>() : null))
            .AddTag(WebProfilerTags.DataCollector);

        container.Register<DbQueryCollector>(c => new DbQueryCollector(
                c.Has(typeof(IDbQueryLogger)) ? c.Get<IDbQueryLogger>() : null))
            .AddTag(WebProfilerTags.DataCollector);

        container.Register<EventCollector>().AddTag(WebProfilerTags.DataCollector);
        container.Register<MessengerCollector>().AddTag(WebProfilerTags.DataCollector);
        container.Register<ExceptionCollector>().AddTag(WebProfilerTags.DataCollector);

        var listenerDef = container.Register<WebProfilerListener>();
        listenerDef.Factory = c =>
        {
            var collectors = container.FindTaggedServiceIds(WebProfilerTags.DataCollector)
                .Select(x => (IDataCollector)c.Get(x.Definition.ServiceType))
                .Distinct()
                .ToList();

            return new WebProfilerListener(
                c.Get<ProfilerStorage>(),
                c.Get<WebDebugToolbarRenderer>(),
                toolbarEnabled,
                collectors);
        };
        listenerDef.AddTag(ServiceTagNames.EventSubscriber);

        container.ScanAssembly(
            typeof(WebProfilerBundle).Assembly,
            t => t.GetCustomAttribute<AsControllerAttribute>() is not null);
    }
}
