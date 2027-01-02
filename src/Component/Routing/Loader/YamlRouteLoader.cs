using System.Reflection;
using Orchestra.Contracts.Config;
using Orchestra.Contracts.Routing.Exception;

namespace Orchestra.Component.Routing.Loader;

public sealed class YamlRouteLoader(IYamlFileParser parser, ITypeResolver typeResolver)
{
    public RouteCollection Load(string configDirectory, string? environment = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(configDirectory);

        var collection = new RouteCollection();
        var loadingStack = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        var baseFile = Path.Combine(configDirectory, RoutingKeys.RoutesFile);
        if (File.Exists(baseFile))
        {
            LoadFile(baseFile, collection, loadingStack);
        }

        if (!string.IsNullOrWhiteSpace(environment))
        {
            var envFile = Path.Combine(configDirectory, string.Format(RoutingKeys.RoutesEnvFilePattern, environment));
            if (File.Exists(envFile))
            {
                LoadFile(envFile, collection, loadingStack);
            }
        }

        return collection;
    }

    public RouteCollection LoadFile(string filePath)
    {
        var collection = new RouteCollection();
        LoadFile(filePath, collection, new HashSet<string>(StringComparer.OrdinalIgnoreCase));
        return collection;
    }

    private void LoadFile(string filePath, RouteCollection target, HashSet<string> loadingStack)
    {
        var fullPath = Path.GetFullPath(filePath);
        if (!loadingStack.Add(fullPath))
        {
            throw new RouteCircularReferenceException(
                fullPath,
                $"Circular route resource import detected for \"{fullPath}\".");
        }

        try
        {
            var doc = parser.ParseFile(fullPath);
            var baseDir = Path.GetDirectoryName(fullPath) ?? Directory.GetCurrentDirectory();

            foreach (var (routeName, rawDef) in doc)
            {
                if (rawDef is not Dictionary<string, object?> map)
                {
                    throw new InvalidOperationException(
                        $"Route definition \"{routeName}\" in \"{fullPath}\" must be a YAML mapping.");
                }

                // Handle resource import entry (e.g. resource: ./admin_routes.yaml)
                if (map.TryGetValue(RoutingKeys.ResourceKey, out var resourceObj) && resourceObj is string resourcePath)
                {
                    LoadImportedResource(baseDir, resourcePath, map, target, loadingStack);
                    continue;
                }

                target.Add(ParseRoute(routeName, map, fullPath));
            }
        }
        finally
        {
            loadingStack.Remove(fullPath);
        }
    }

    private void LoadImportedResource(
        string baseDir,
        string resourcePath,
        Dictionary<string, object?> map,
        RouteCollection target,
        HashSet<string> loadingStack)
    {
        var resolvedPath = Path.IsPathRooted(resourcePath)
            ? resourcePath
            : Path.Combine(baseDir, resourcePath);

        if (!File.Exists(resolvedPath))
        {
            throw new FileNotFoundException($"Imported route resource \"{resourcePath}\" was not found.", resolvedPath);
        }

        var subCollection = new RouteCollection();
        LoadFile(resolvedPath, subCollection, loadingStack);

        if (map.TryGetValue(RoutingKeys.PrefixKey, out var prefixObj) && prefixObj is string prefix)
            subCollection.AddPrefix(prefix);

        if (map.TryGetValue(RoutingKeys.NamePrefixKey, out var namePrefixObj) && namePrefixObj is string namePrefix)
            subCollection.AddNamePrefix(namePrefix);

        var defaults = ParseObjectMap(map, RoutingKeys.DefaultsKey);
        if (defaults.Count > 0)
            subCollection.AddDefaults(defaults);

        var requirements = ParseStringMap(map, RoutingKeys.RequirementsKey);
        if (requirements.Count > 0)
            subCollection.AddRequirements(requirements);

        if (map.TryGetValue(RoutingKeys.HostKey, out var hostObj) && hostObj is string host)
            subCollection.SetHost(host);

        var schemes = ParseStringList(map, RoutingKeys.SchemesKey);
        if (schemes.Length > 0)
            subCollection.SetSchemes(schemes);

        var methods = ParseStringList(map, RoutingKeys.MethodsKey);
        if (methods.Length > 0)
            subCollection.SetMethods(methods);

        target.AddCollection(subCollection);
    }

    private Route ParseRoute(string routeName, Dictionary<string, object?> map, string filePath)
    {
        if (!map.TryGetValue(RoutingKeys.PathKey, out var pathObj) || pathObj is not string path || string.IsNullOrWhiteSpace(path))
        {
            throw new InvalidOperationException(
                $"Route \"{routeName}\" in \"{filePath}\" is missing a valid \"{RoutingKeys.PathKey}\" entry.");
        }

        var defaults = ParseObjectMap(map, RoutingKeys.DefaultsKey);

        if (map.TryGetValue(RoutingKeys.ControllerKey, out var ctrlObj) && ctrlObj is string controllerSpec && !string.IsNullOrWhiteSpace(controllerSpec))
        {
            var parts = controllerSpec.Split(RoutingKeys.ControllerSeparator, 2, StringSplitOptions.TrimEntries);
            if (parts.Length != 2 || string.IsNullOrWhiteSpace(parts[0]) || string.IsNullOrWhiteSpace(parts[1]))
            {
                throw new InvalidOperationException(
                    $"Route \"{routeName}\" in \"{filePath}\" has invalid controller specification \"{controllerSpec}\". Expected \"Namespace.Controller::Method\".");
            }

            var controllerType = typeResolver.Resolve(parts[0])
                ?? throw new InvalidOperationException(
                    $"Route \"{routeName}\" in \"{filePath}\" references unknown controller type \"{parts[0]}\".");

            var methodInfo = controllerType.GetMethod(parts[1], BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static)
                ?? throw new InvalidOperationException(
                    $"Route \"{routeName}\" in \"{filePath}\" references missing method \"{parts[1]}\" on controller \"{controllerType.FullName}\".");

            defaults[RoutingKeys.ControllerAttribute] = new ControllerReference(controllerType, methodInfo);
        }

        var methods = ParseStringList(map, RoutingKeys.MethodsKey);
        var schemes = ParseStringList(map, RoutingKeys.SchemesKey);
        var requirements = ParseStringMap(map, RoutingKeys.RequirementsKey);
        var options = ParseObjectMap(map, RoutingKeys.OptionsKey);
        var host = map.TryGetValue(RoutingKeys.HostKey, out var hostObj) ? hostObj?.ToString() : null;
        var priority = map.TryGetValue(RoutingKeys.PriorityKey, out var prioObj) && prioObj is not null
            ? Convert.ToInt32(prioObj, System.Globalization.CultureInfo.InvariantCulture)
            : 0;

        return new Route(routeName, path, methods, defaults, requirements, schemes, host, options, priority);
    }

    private static string[] ParseStringList(Dictionary<string, object?> map, string key)
    {
        if (!map.TryGetValue(key, out var raw) || raw is null)
            return [];

        if (raw is string single)
            return [single];

        if (raw is IEnumerable<object?> list)
            return list.Where(x => x is not null).Select(x => x!.ToString()!).ToArray();

        return [];
    }

    private static Dictionary<string, string> ParseStringMap(Dictionary<string, object?> map, string key)
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        if (!map.TryGetValue(key, out var raw) || raw is not Dictionary<string, object?> inner)
            return result;

        foreach (var (k, v) in inner)
        {
            if (v is not null)
                result[k] = v.ToString()!;
        }

        return result;
    }

    private static Dictionary<string, object?> ParseObjectMap(Dictionary<string, object?> map, string key)
    {
        var result = new Dictionary<string, object?>(StringComparer.Ordinal);
        if (!map.TryGetValue(key, out var raw) || raw is not Dictionary<string, object?> inner)
            return result;

        foreach (var (k, v) in inner)
        {
            result[k] = v;
        }

        return result;
    }
}
