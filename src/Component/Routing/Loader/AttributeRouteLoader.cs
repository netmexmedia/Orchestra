using System.Reflection;
using Orchestra.Component.Routing.Attribute;

namespace Orchestra.Component.Routing.Loader;

public record ControllerReference(Type ControllerType, MethodInfo Method);

public static class AttributeRouteLoader
{
    public static RouteCollection LoadFromTypes(IEnumerable<Type> controllerTypes)
    {
        var collection = new RouteCollection();

        foreach (var type in controllerTypes)
        {
            if (type.IsAbstract || type.IsInterface)
                continue;

            var classRoute = type.GetCustomAttribute<RouteAttribute>();
            var prefix = classRoute is not null ? "/" + classRoute.Path.Trim('/') : string.Empty;
            if (prefix == "/") prefix = string.Empty;

            foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                var methodRoutes = method.GetCustomAttributes<RouteAttribute>();
                var index = 0;

                foreach (var attr in methodRoutes)
                {
                    var fullPath = prefix + "/" + attr.Path.Trim('/');
                    var routeName = attr.Name ?? $"{type.Name.ToLowerInvariant()}_{method.Name.ToLowerInvariant()}_{index++}";

                    var methods = attr.Methods.Length > 0
                        ? attr.Methods
                        : (classRoute?.Methods ?? []);

                    var defaults = new Dictionary<string, object?>(attr.Defaults)
                    {
                        ["_controller"] = new ControllerReference(type, method)
                    };

                    collection.Add(new Route(routeName, fullPath, methods, defaults, attr.Requirements));
                }
            }
        }

        return collection;
    }
}