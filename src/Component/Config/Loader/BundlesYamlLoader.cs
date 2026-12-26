using Orchestra.Component.Config.Definition;
using Orchestra.Contracts.Config;

namespace Orchestra.Component.Config.Loader;

public sealed class BundlesYamlLoader(IYamlFileParser parser, ITypeResolver typeResolver)
{
    public IReadOnlyList<TBundle> Load<TBundle>(string configDirectory, string environment) where TBundle : class
    {
        var path = Path.Combine(configDirectory, ConfigKeys.BundlesFile);
        if (!File.Exists(path))
            return [];

        var doc = parser.ParseFile(path);
        if (!doc.TryGetValue(ConfigKeys.BundlesSection, out var bundlesObj) ||
            bundlesObj is not Dictionary<string, object?> bundlesMap)
            return [];

        var results = new List<TBundle>();
        foreach (var (typeName, envsObj) in bundlesMap)
        {
            if (!IsEnabledForEnvironment(envsObj, environment))
                continue;

            var bundleType = typeResolver.Resolve(typeName);
            if (bundleType is not null && Activator.CreateInstance(bundleType) is TBundle instance)
                results.Add(instance);
        }

        return results;
    }

    private static bool IsEnabledForEnvironment(object? envsObj, string environment)
    {
        if (envsObj is not IEnumerable<object?> list)
            return false;

        var envs = list.Select(x => x?.ToString()).Where(s => !string.IsNullOrWhiteSpace(s)).ToList();
        return envs.Contains(ConfigKeys.AllEnvironments, StringComparer.OrdinalIgnoreCase) ||
               envs.Contains(environment, StringComparer.OrdinalIgnoreCase);
    }
}