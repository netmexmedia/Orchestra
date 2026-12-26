using Orchestra.Component.Config.Definition;
using Orchestra.Contracts.Config;

namespace Orchestra.Component.Config.Loader;

public sealed class PackageConfigLoader(IYamlFileParser parser)
{
    public ConfigurationTree Load(string configDirectory, string environment)
    {
        var merged = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
        var packagesDir = Path.Combine(configDirectory, ConfigKeys.PackagesDirectory);

        LoadDirectory(packagesDir, merged);
        LoadDirectory(Path.Combine(packagesDir, environment), merged);

        return new ConfigurationTree(merged);
    }

    private void LoadDirectory(string directory, Dictionary<string, object?> target)
    {
        if (!Directory.Exists(directory))
            return;

        foreach (var file in Directory.GetFiles(directory, ConfigKeys.YamlSearchPattern).OrderBy(f => f, StringComparer.Ordinal))
        {
            DeepMerge(target, parser.ParseFile(file));
        }
    }

    private static void DeepMerge(Dictionary<string, object?> target, Dictionary<string, object?> source)
    {
        foreach (var (key, value) in source)
        {
            if (target.TryGetValue(key, out var existing) &&
                existing is Dictionary<string, object?> existingDict &&
                value is Dictionary<string, object?> incomingDict)
            {
                DeepMerge(existingDict, incomingDict);
            }
            else
            {
                target[key] = value;
            }
        }
    }
}