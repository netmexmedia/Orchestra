using System.Reflection;
using Orchestra.Contracts.Routing.Attribute;

namespace Orchestra.Component.Routing.Loader;

public static class AttributeRouteLoader
{
    public static RouteCollection LoadFromTypes(IEnumerable<Type> controllerTypes)
    {
        ArgumentNullException.ThrowIfNull(controllerTypes);

        var collection = new RouteCollection();
        var autoNameCounters = new Dictionary<string, int>(StringComparer.Ordinal);

        foreach (var type in controllerTypes)
        {
            if (type.IsAbstract || type.IsInterface)
                continue;

            var classRoutes = type.GetCustomAttributes<RouteAttribute>(inherit: false).ToArray();
            var effectiveClassRoutes = classRoutes.Length > 0 ? classRoutes : [null];

            foreach (var classRoute in effectiveClassRoutes)
            {
                var prefix = classRoute is not null ? NormalizePrefix(classRoute.Path) : string.Empty;

                foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
                {
                    var methodRoutes = method.GetCustomAttributes<RouteAttribute>(inherit: false).ToArray();
                    if (methodRoutes.Length == 0)
                        continue;

                    foreach (var attr in methodRoutes)
                    {
                        var fullPath = CombinePaths(prefix, attr.Path);
                        var routeName = ResolveRouteName(type, method, classRoute, attr, autoNameCounters);

                        var methods = attr.Methods.Length > 0
                            ? attr.Methods
                            : (classRoute?.Methods ?? []);

                        var schemes = attr.Schemes.Length > 0
                            ? attr.Schemes
                            : (classRoute?.Schemes ?? []);

                        var host = !string.IsNullOrWhiteSpace(attr.Host)
                            ? attr.Host
                            : classRoute?.Host;

                        var priority = attr.Priority != 0
                            ? attr.Priority
                            : (classRoute?.Priority ?? 0);

                        var defaults = new Dictionary<string, object?>(StringComparer.Ordinal);
                        if (classRoute is not null)
                        {
                            foreach (var (k, v) in classRoute.ParseDefaults())
                                defaults[k] = v;
                        }
                        foreach (var (k, v) in attr.ParseDefaults())
                            defaults[k] = v;

                        defaults[RoutingKeys.ControllerAttribute] = new ControllerReference(type, method);

                        var requirements = new Dictionary<string, string>(StringComparer.Ordinal);
                        if (classRoute is not null)
                        {
                            foreach (var (k, v) in classRoute.ParseRequirements())
                                requirements[k] = v;
                        }
                        foreach (var (k, v) in attr.ParseRequirements())
                            requirements[k] = v;

                        collection.Add(new Route(
                            routeName,
                            fullPath,
                            methods,
                            defaults,
                            requirements,
                            schemes,
                            host,
                            priority: priority));
                    }
                }
            }
        }

        return collection;
    }

    private static string ResolveRouteName(
        Type type,
        MethodInfo method,
        RouteAttribute? classRoute,
        RouteAttribute methodRoute,
        Dictionary<string, int> counters)
    {
        if (!string.IsNullOrWhiteSpace(methodRoute.Name))
        {
            return !string.IsNullOrWhiteSpace(classRoute?.Name)
                ? classRoute.Name + methodRoute.Name
                : methodRoute.Name;
        }

        var typeKey = (type.FullName ?? type.Name).Replace('.', '_').Replace('+', '_').ToLowerInvariant();
        var baseName = $"{typeKey}_{method.Name.ToLowerInvariant()}";

        if (!counters.TryGetValue(baseName, out var index))
        {
            counters[baseName] = 1;
            return $"{baseName}_0";
        }

        counters[baseName] = index + 1;
        return $"{baseName}_{index}";
    }

    private static string NormalizePrefix(string path)
    {
        var trimmed = path.Trim().Trim('/');
        return string.IsNullOrEmpty(trimmed) ? string.Empty : "/" + trimmed;
    }

    private static string CombinePaths(string prefix, string subPath)
    {
        var trimmedSub = subPath.Trim();
        if (string.IsNullOrEmpty(trimmedSub) || trimmedSub == "/")
        {
            return string.IsNullOrEmpty(prefix) ? "/" : prefix;
        }

        var normalizedSub = trimmedSub.StartsWith('/') ? trimmedSub : "/" + trimmedSub;
        return string.IsNullOrEmpty(prefix) ? normalizedSub : prefix + normalizedSub;
    }
}
