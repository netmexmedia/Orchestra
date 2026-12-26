using Orchestra.Component.Config.Loader;
using Orchestra.Contracts.Config;

namespace Orchestra.Component.Routing.Loader;

public sealed class YamlRouteLoader(IYamlFileParser parser, ITypeResolver typeResolver)
{
    public RouteCollection Load(string configDirectory, string environment)
    {
        var collection = new RouteCollection();
        var files = new[]
        {
            Path.Combine(configDirectory, RoutingKeys.RoutesFile),
            Path.Combine(configDirectory, string.Format(RoutingKeys.RoutesEnvFilePattern, environment))
        };

        foreach (var file in files.Where(File.Exists))
        {
            var doc = parser.ParseFile(file);
            foreach (var (routeName, rawDef) in doc)
            {
                if (rawDef is not Dictionary<string, object?> map)
                    continue;

                if (!map.TryGetValue(RoutingKeys.PathKey, out var pathObj) || pathObj is not string path || string.IsNullOrWhiteSpace(path))
                    continue;

                if (!map.TryGetValue(RoutingKeys.ControllerKey, out var ctrlObj) || ctrlObj is not string controllerSpec)
                    continue;

                var parts = controllerSpec.Split(RoutingKeys.ControllerSeparator, 2, StringSplitOptions.TrimEntries);
                if (parts.Length != 2)
                    continue;

                var controllerType = typeResolver.Resolve(parts[0]);
                var methodInfo = controllerType?.GetMethod(parts[1]);
                if (controllerType is null || methodInfo is null)
                    continue;

                var methods = map.TryGetValue(RoutingKeys.MethodsKey, out var methodsObj) && methodsObj is IEnumerable<object?> list
                    ? list.Where(m => m is not null).Select(m => m!.ToString()!.ToUpperInvariant()).ToArray()
                    : Array.Empty<string>();

                var requirements = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                if (map.TryGetValue(RoutingKeys.RequirementsKey, out var reqObj) && reqObj is Dictionary<string, object?> reqMap)
                {
                    foreach (var (k, v) in reqMap)
                    {
                        if (v is not null)
                            requirements[k] = v.ToString()!;
                    }
                }

                var defaults = new Dictionary<string, object?>
                {
                    [RoutingKeys.ControllerAttribute] = new ControllerReference(controllerType, methodInfo)
                };
                collection.Add(new Route(routeName, path, methods, defaults: defaults, requirements: requirements));
            }
        }

        return collection;
    }
}
