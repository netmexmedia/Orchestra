using System.Reflection;
using Orchestra.Component.Config.Definition;
using Orchestra.Component.Config.Exception;
using Orchestra.Component.DependencyInjection;
using Orchestra.Contracts.Config;

namespace Orchestra.Component.Config.Loader;

public sealed class YamlServiceLoader(IYamlFileParser parser, ITypeResolver typeResolver)
{
    private static readonly MethodInfo RegisterGenericMethod = typeof(ContainerBuilder)
        .GetMethods(BindingFlags.Public | BindingFlags.Instance)
        .First(m => m.Name == nameof(ContainerBuilder.Register) && m.GetGenericArguments().Length == 2);

    public void LoadEmbeddedResources(Assembly bundleAssembly, ContainerBuilder container)
    {
        var resourceNames = bundleAssembly.GetManifestResourceNames()
            .Where(n => n.Contains(ConfigKeys.EmbeddedConfigSegment, StringComparison.OrdinalIgnoreCase) &&
                        n.EndsWith(ConfigKeys.YamlExtension, StringComparison.OrdinalIgnoreCase))
            .OrderBy(n => n, StringComparer.Ordinal);

        foreach (var resourceName in resourceNames)
        {
            using var stream = bundleAssembly.GetManifestResourceStream(resourceName);
            if (stream is null) continue;

            var doc = parser.ParseStream(stream);
            LoadParameters(doc, container);
            LoadServices(doc, container);
        }
    }

    public void Load(string configDirectory, ContainerBuilder container, string environment)
    {
        var candidateFiles = new[]
        {
            Path.Combine(configDirectory, ConfigKeys.ServicesFile),
            Path.Combine(configDirectory, string.Format(ConfigKeys.ServicesEnvFilePattern, environment))
        };

        foreach (var file in candidateFiles.Where(File.Exists))
        {
            var doc = parser.ParseFile(file);
            LoadParameters(doc, container);
            LoadServices(doc, container);
        }
    }

    private static void LoadParameters(Dictionary<string, object?> doc, ContainerBuilder container)
    {
        if (!doc.TryGetValue(ConfigKeys.ParametersSection, out var paramsObj) ||
            paramsObj is not Dictionary<string, object?> parameters)
            return;

        foreach (var (key, value) in parameters)
            container.SetParameter(key, value);
    }

    private void LoadServices(Dictionary<string, object?> doc, ContainerBuilder container)
    {
        if (!doc.TryGetValue(ConfigKeys.ServicesSection, out var servicesObj) ||
            servicesObj is not Dictionary<string, object?> services)
            return;

        foreach (var (serviceKey, defObj) in services)
            RegisterService(serviceKey, defObj, container);
    }

    private void RegisterService(string serviceKey, object? defObj, ContainerBuilder container)
    {
        var serviceType = typeResolver.Resolve(serviceKey);
        if (serviceType is null)
            return;

        if (defObj is string aliasTarget && aliasTarget.StartsWith(ConfigKeys.AliasPrefix))
        {
            RegisterAlias(serviceType, aliasTarget[1..], container);
            return;
        }

        var map = defObj switch
        {
            null => new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase),
            Dictionary<string, object?> dict => dict,
            _ => null
        };

        if (map is null)
            return;

        if (map.TryGetValue(ConfigKeys.ServiceAlias, out var aliasObj) && aliasObj is string aliasStr)
        {
            RegisterAlias(serviceType, aliasStr.TrimStart(ConfigKeys.AliasPrefix), container);
            return;
        }

        Type implType;
        if (map.TryGetValue(ConfigKeys.ServiceClass, out var classObj) && classObj is string className)
        {
            implType = typeResolver.Resolve(className)
                ?? throw new TypeResolutionException(
                    className,
                    $"Cannot resolve service implementation class \"{className}\" for \"{serviceKey}\".");
        }
        else
        {
            implType = serviceType;
        }

        if (!serviceType.IsAssignableFrom(implType))
        {
            throw new ServiceConfigurationException(
                $"Implementation \"{implType.FullName}\" does not implement or inherit \"{serviceType.FullName}\".",
                serviceKey);
        }

        var lifetime = map.TryGetValue(ConfigKeys.ServiceLifetime, out var ltObj) &&
                       Enum.TryParse<ServiceLifetime>(ltObj?.ToString(), ignoreCase: true, out var parsedLifetime)
            ? parsedLifetime
            : ServiceLifetime.Singleton;

        RegisterGenericMethod.MakeGenericMethod(serviceType, implType).Invoke(container, [lifetime]);
        var definition = container.Definitions[serviceType];
        definition.Factory = null;

        if (map.TryGetValue(ConfigKeys.ServiceArguments, out var argsObj) && argsObj is IEnumerable<object?> rawArgs)
        {
            var argList = rawArgs.ToList();
            definition.Factory = c =>
            {
                var resolvedArgs = argList.Select(arg => ResolveArgument(arg, c)).ToArray();
                return Activator.CreateInstance(implType, resolvedArgs)
                       ?? throw new ServiceConfigurationException(
                           $"Failed to instantiate \"{implType.FullName}\" with YAML arguments.",
                           serviceKey);
            };
        }

        ApplyTags(map, definition);
    }

    private object? ResolveArgument(object? rawArg, IOrchestraContainer container)
    {
        if (rawArg is not string str)
            return rawArg;

        if (str.StartsWith(ConfigKeys.AliasPrefix))
        {
            var refType = typeResolver.Resolve(str[1..])
                ?? throw new ServiceConfigurationException($"Unknown service reference \"{str}\" in YAML configuration.");
            return container.Get(refType);
        }

        if (str.Length > 2 &&
            str.StartsWith(ConfigKeys.ParameterWrapper) &&
            str.EndsWith(ConfigKeys.ParameterWrapper))
        {
            var paramName = str[1..^1];
            return container is ContainerBuilder cb && cb.HasParameter(paramName)
                ? cb.GetParameter(paramName)
                : ConfigurationTree.ResolvePlaceholders(str);
        }

        return str;
    }

    private void RegisterAlias(Type serviceType, string targetTypeName, ContainerBuilder container)
    {
        var targetType = typeResolver.Resolve(targetTypeName);
        if (targetType is not null)
            container.SetAlias(serviceType, targetType);
    }

    private static void ApplyTags(Dictionary<string, object?> map, ServiceDefinition definition)
    {
        if (!map.TryGetValue(ConfigKeys.ServiceTags, out var tagsObj) || tagsObj is not IEnumerable<object?> tagList)
            return;

        foreach (var tagEntry in tagList)
        {
            if (tagEntry is string tagName)
            {
                definition.AddTag(tagName);
            }
            else if (tagEntry is Dictionary<string, object?> tagDict &&
                     tagDict.TryGetValue(ConfigKeys.TagName, out var nameObj) &&
                     nameObj is string namedTag)
            {
                var attributes = tagDict
                    .Where(kv => !kv.Key.Equals(ConfigKeys.TagName, StringComparison.OrdinalIgnoreCase))
                    .ToDictionary(kv => kv.Key, kv => kv.Value);
                definition.AddTag(namedTag, attributes);
            }
        }
    }
}
