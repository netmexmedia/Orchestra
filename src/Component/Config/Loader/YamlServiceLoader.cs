using System.Globalization;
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
            LoadDocument(doc, container, currentDirectory: null, visitedFiles: new HashSet<string>(StringComparer.OrdinalIgnoreCase));
        }
    }

    public void Load(string configDirectory, ContainerBuilder container, string environment)
    {
        var candidateFiles = new[]
        {
            Path.Combine(configDirectory, ConfigKeys.ServicesFile),
            Path.Combine(configDirectory, string.Format(ConfigKeys.ServicesEnvFilePattern, environment))
        };

        var visitedFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var file in candidateFiles.Where(File.Exists))
        {
            LoadFileRecursive(file, container, visitedFiles);
        }
    }

    private void LoadFileRecursive(string filePath, ContainerBuilder container, HashSet<string> visitedFiles)
    {
        var fullPath = Path.GetFullPath(filePath);
        if (!visitedFiles.Add(fullPath))
            return;

        var doc = parser.ParseFile(fullPath);
        LoadDocument(doc, container, Path.GetDirectoryName(fullPath), visitedFiles);
    }

    private void LoadDocument(
        Dictionary<string, object?> doc,
        ContainerBuilder container,
        string? currentDirectory,
        HashSet<string> visitedFiles)
    {
        ProcessImports(doc, container, currentDirectory, visitedFiles);
        LoadParameters(doc, container);
        LoadServices(doc, container);
    }

    private void ProcessImports(
        Dictionary<string, object?> doc,
        ContainerBuilder container,
        string? currentDirectory,
        HashSet<string> visitedFiles)
    {
        if (!doc.TryGetValue(ConfigKeys.ImportsSection, out var importsObj) ||
            importsObj is not IEnumerable<object?> importsList)
            return;

        var locator = currentDirectory is not null ? new FileLocator(currentDirectory) : null;

        foreach (var entry in importsList)
        {
            string? resource = null;
            var ignoreErrors = false;

            if (entry is string resourceStr)
            {
                resource = resourceStr;
            }
            else if (entry is Dictionary<string, object?> importDict &&
                     importDict.TryGetValue(ConfigKeys.ImportResource, out var resObj) &&
                     resObj is string dictResource)
            {
                resource = dictResource;
                if (importDict.TryGetValue(ConfigKeys.ImportIgnoreErrors, out var ignoreObj) && ignoreObj is bool b)
                    ignoreErrors = b;
            }

            if (string.IsNullOrWhiteSpace(resource) || locator is null)
                continue;

            try
            {
                var located = locator.Locate(resource, currentDirectory);
                LoadFileRecursive(located, container, visitedFiles);
            }
            catch (FileLocatorFileNotFoundException) when (ignoreErrors)
            {
                // Ignored when ignore_errors: true
            }
            catch (System.Exception ex) when (!ignoreErrors)
            {
                throw new FileLoaderLoadException(resource, currentDirectory, ex.Message, ex);
            }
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
        var resolvedKeyType = typeResolver.Resolve(serviceKey);

        if (defObj is string aliasTarget && aliasTarget.StartsWith(ConfigKeys.AliasPrefix))
        {
            var serviceTypeForAlias = resolvedKeyType
                ?? throw new TypeResolutionException(serviceKey, $"Cannot resolve alias source type \"{serviceKey}\".");
            RegisterAlias(serviceTypeForAlias, aliasTarget[1..], container);
            return;
        }

        var map = defObj switch
        {
            null => new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase),
            Dictionary<string, object?> dict => dict,
            _ => throw new ServiceConfigurationException(
                $"Invalid service definition for \"{serviceKey}\": expected map or alias string.",
                serviceKey)
        };

        if (map.TryGetValue(ConfigKeys.ServiceAlias, out var aliasObj) && aliasObj is string aliasStr)
        {
            var serviceTypeForAlias = resolvedKeyType
                ?? throw new TypeResolutionException(serviceKey, $"Cannot resolve alias source type \"{serviceKey}\".");
            RegisterAlias(serviceTypeForAlias, aliasStr.TrimStart(ConfigKeys.AliasPrefix), container);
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
            implType = resolvedKeyType
                ?? throw new TypeResolutionException(
                    serviceKey,
                    $"Cannot resolve service type \"{serviceKey}\" and no \"{ConfigKeys.ServiceClass}\" was specified.");
        }

        var registrationType = resolvedKeyType ?? implType;

        if (!registrationType.IsAssignableFrom(implType))
        {
            throw new ServiceConfigurationException(
                $"Implementation \"{implType.FullName}\" does not implement or inherit \"{registrationType.FullName}\".",
                serviceKey);
        }

        var lifetime = map.TryGetValue(ConfigKeys.ServiceLifetime, out var ltObj) &&
                       Enum.TryParse<ServiceLifetime>(ltObj?.ToString(), ignoreCase: true, out var parsedLifetime)
            ? parsedLifetime
            : ServiceLifetime.Singleton;

        RegisterGenericMethod.MakeGenericMethod(registrationType, implType).Invoke(container, [lifetime]);
        var definition = container.Definitions[registrationType];
        definition.Factory = null;

        if (map.TryGetValue(ConfigKeys.ServiceArguments, out var argsObj) && argsObj is not null)
        {
            ConfigureExplicitArguments(serviceKey, implType, argsObj, definition);
        }

        ApplyTags(map, definition);
    }

    private void ConfigureExplicitArguments(
        string serviceKey,
        Type implType,
        object argsObj,
        ServiceDefinition definition)
    {
        if (argsObj is Dictionary<string, object?> namedArgs)
        {
            definition.Factory = c => InstantiateWithNamedArguments(serviceKey, implType, namedArgs, c);
            return;
        }

        if (argsObj is IEnumerable<object?> rawArgs)
        {
            var argList = rawArgs.ToList();
            definition.Factory = c => InstantiateWithPositionalArguments(serviceKey, implType, argList, c);
            return;
        }

        throw new ServiceConfigurationException(
            $"Invalid \"{ConfigKeys.ServiceArguments}\" definition for \"{serviceKey}\": expected list or map.",
            serviceKey);
    }

    private object InstantiateWithPositionalArguments(
        string serviceKey,
        Type implType,
        List<object?> rawArgs,
        IOrchestraContainer container)
    {
        var resolvedValues = rawArgs.Select(arg => ResolveArgument(arg, container)).ToArray();

        var constructors = implType.GetConstructors(BindingFlags.Public | BindingFlags.Instance)
            .OrderByDescending(ctor => ctor.GetParameters().Length)
            .ToList();

        foreach (var ctor in constructors)
        {
            var parameters = ctor.GetParameters();
            if (resolvedValues.Length > parameters.Length)
                continue;

            var requiredCount = parameters.TakeWhile(p => !p.IsOptional).Count();
            if (resolvedValues.Length < requiredCount)
                continue;

            var allRemainingOptional = true;
            for (var i = resolvedValues.Length; i < parameters.Length; i++)
            {
                if (!parameters[i].IsOptional)
                {
                    allRemainingOptional = false;
                    break;
                }
            }

            if (!allRemainingOptional)
                continue;

            if (TryBindPositionalParameters(parameters, resolvedValues, out var finalArgs))
            {
                return ctor.Invoke(finalArgs);
            }
        }

        throw new ServiceConfigurationException(
            $"No matching public constructor found on \"{implType.FullName}\" for {resolvedValues.Length} YAML argument(s).",
            serviceKey);
    }

    private object InstantiateWithNamedArguments(
        string serviceKey,
        Type implType,
        Dictionary<string, object?> namedArgs,
        IOrchestraContainer container)
    {
        var normalizedArgs = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
        foreach (var (key, val) in namedArgs)
        {
            var cleanName = key.TrimStart('$');
            normalizedArgs[cleanName] = ResolveArgument(val, container);
        }

        var constructors = implType.GetConstructors(BindingFlags.Public | BindingFlags.Instance)
            .OrderByDescending(ctor => ctor.GetParameters().Length)
            .ToList();

        foreach (var ctor in constructors)
        {
            var parameters = ctor.GetParameters();
            var paramNames = new HashSet<string>(parameters.Select(p => p.Name ?? string.Empty), StringComparer.OrdinalIgnoreCase);

            if (!normalizedArgs.Keys.All(paramNames.Contains))
                continue;

            var finalArgs = new object?[parameters.Length];
            var matchedAll = true;

            for (var i = 0; i < parameters.Length; i++)
            {
                var param = parameters[i];
                if (param.Name is not null && normalizedArgs.TryGetValue(param.Name, out var supplied))
                {
                    if (!TryCoerceArgument(supplied, param.ParameterType, out var coerced))
                    {
                        matchedAll = false;
                        break;
                    }
                    finalArgs[i] = coerced;
                }
                else if (param.IsOptional)
                {
                    finalArgs[i] = param.DefaultValue;
                }
                else if (container.Has(param.ParameterType))
                {
                    finalArgs[i] = container.Get(param.ParameterType);
                }
                else
                {
                    matchedAll = false;
                    break;
                }
            }

            if (matchedAll)
                return ctor.Invoke(finalArgs);
        }

        throw new ServiceConfigurationException(
            $"No matching public constructor found on \"{implType.FullName}\" for named YAML arguments ({string.Join(", ", normalizedArgs.Keys)}).",
            serviceKey);
    }

    private static bool TryBindPositionalParameters(
        ParameterInfo[] parameters,
        object?[] resolvedValues,
        out object?[] finalArgs)
    {
        finalArgs = new object?[parameters.Length];

        for (var i = 0; i < resolvedValues.Length; i++)
        {
            if (!TryCoerceArgument(resolvedValues[i], parameters[i].ParameterType, out var coerced))
                return false;

            finalArgs[i] = coerced;
        }

        for (var i = resolvedValues.Length; i < parameters.Length; i++)
        {
            finalArgs[i] = parameters[i].DefaultValue;
        }

        return true;
    }

    private static bool TryCoerceArgument(object? value, Type targetType, out object? coerced)
    {
        if (value is null)
        {
            var isNullable = !targetType.IsValueType || Nullable.GetUnderlyingType(targetType) is not null;
            coerced = null;
            return isNullable;
        }

        var underlyingType = Nullable.GetUnderlyingType(targetType) ?? targetType;

        if (underlyingType.IsInstanceOfType(value))
        {
            coerced = value;
            return true;
        }

        if (underlyingType.IsEnum && value is string enumStr &&
            Enum.TryParse(underlyingType, enumStr, ignoreCase: true, out var enumVal))
        {
            coerced = enumVal;
            return true;
        }

        if (value is string s)
        {
            if (underlyingType == typeof(int) && int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var i))
            {
                coerced = i;
                return true;
            }
            if (underlyingType == typeof(long) && long.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var l))
            {
                coerced = l;
                return true;
            }
            if (underlyingType == typeof(double) && double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var d))
            {
                coerced = d;
                return true;
            }
            if (underlyingType == typeof(float) && float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var f))
            {
                coerced = f;
                return true;
            }
            if (underlyingType == typeof(decimal) && decimal.TryParse(s, NumberStyles.Number, CultureInfo.InvariantCulture, out var dec))
            {
                coerced = dec;
                return true;
            }
            if (underlyingType == typeof(bool) && bool.TryParse(s, out var b))
            {
                coerced = b;
                return true;
            }
        }

        if (value is int intVal)
        {
            if (underlyingType == typeof(long)) { coerced = (long)intVal; return true; }
            if (underlyingType == typeof(double)) { coerced = (double)intVal; return true; }
            if (underlyingType == typeof(float)) { coerced = (float)intVal; return true; }
            if (underlyingType == typeof(decimal)) { coerced = (decimal)intVal; return true; }
        }

        if (value is long longVal)
        {
            if (underlyingType == typeof(int) && longVal is >= int.MinValue and <= int.MaxValue) { coerced = (int)longVal; return true; }
            if (underlyingType == typeof(double)) { coerced = (double)longVal; return true; }
            if (underlyingType == typeof(float)) { coerced = (float)longVal; return true; }
            if (underlyingType == typeof(decimal)) { coerced = (decimal)longVal; return true; }
        }

        if (value is double doubleVal)
        {
            if (underlyingType == typeof(float)) { coerced = (float)doubleVal; return true; }
            if (underlyingType == typeof(decimal)) { coerced = (decimal)doubleVal; return true; }
        }

        coerced = null;
        return false;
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
            if (container is ContainerBuilder cb && cb.HasParameter(paramName))
            {
                var paramVal = cb.GetParameter(paramName);
                return paramVal is string paramStr
                    ? ConfigurationTree.ResolvePlaceholders(paramStr)
                    : paramVal;
            }

            return ConfigurationTree.ResolvePlaceholders(str);
        }

        return str;
    }

    private void RegisterAlias(Type serviceType, string targetTypeName, ContainerBuilder container)
    {
        var targetType = typeResolver.Resolve(targetTypeName)
            ?? throw new TypeResolutionException(
                targetTypeName,
                $"Cannot resolve alias target \"{targetTypeName}\" for \"{serviceType.FullName}\".");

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
