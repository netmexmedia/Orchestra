using System.Reflection;
using Orchestra.Component.Config.Loader;
using Orchestra.Component.DependencyInjection;
using Orchestra.Component.DependencyInjection.Compiler;
using Orchestra.Component.Routing.Attribute;
using Orchestra.Component.Routing.Loader;

namespace Orchestra.Bundle.FrameworkBundle.DependencyInjection.Compiler;

public sealed class RegisterRoutesPass : ICompilerPass
{
    public void Process(ContainerBuilder builder)
    {
        var controllerTypes = builder.Definitions.Values
            .Where(d => d.HasTag(ServiceTagNames.Controller) ||
                        d.ImplementationType.GetCustomAttribute<RouteAttribute>() is not null)
            .Select(d => d.ImplementationType)
            .Distinct();

        var routes = AttributeRouteLoader.LoadFromTypes(controllerTypes);

        var configDir = builder.HasParameter(FrameworkParameters.KernelConfigDir)
            ? builder.GetParameter(FrameworkParameters.KernelConfigDir)?.ToString() ?? Path.Combine(Directory.GetCurrentDirectory(), FrameworkParameters.DefaultConfigDir)
            : Path.Combine(Directory.GetCurrentDirectory(), FrameworkParameters.DefaultConfigDir);

        var env = builder.HasParameter(FrameworkParameters.KernelEnvironment)
            ? builder.GetParameter(FrameworkParameters.KernelEnvironment)?.ToString() ?? FrameworkParameters.DefaultEnvironment
            : FrameworkParameters.DefaultEnvironment;

        var yamlRoutes = new YamlRouteLoader(new YamlDotNetFileParser(), new AppDomainTypeResolver())
            .Load(configDir, env);

        foreach (var route in yamlRoutes.All())
            routes.Add(route);

        builder.TryRegisterInstance(routes);
    }
}