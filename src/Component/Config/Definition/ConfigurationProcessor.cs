using Orchestra.Component.Config.Exception;
using Orchestra.Contracts.Config;

namespace Orchestra.Component.Config.Definition;

public sealed class ConfigurationProcessor
{
    public Dictionary<string, object?> Process(
        IConfiguration configuration,
        IEnumerable<Dictionary<string, object?>> configs)
    {
        if (configuration.GetConfigTreeBuilder() is not TreeBuilder treeBuilder)
        {
            throw new InvalidConfigurationException(
                string.Empty,
                $"Configuration \"{configuration.GetType().FullName}\" must return a {nameof(TreeBuilder)} instance.");
        }

        return ProcessTree(treeBuilder.BuildTree(), configs);
    }

    public ConfigurationTree ProcessConfiguration(
        IConfiguration configuration,
        IEnumerable<Dictionary<string, object?>> configs)
    {
        var processed = Process(configuration, configs);
        return new ConfigurationTree(processed);
    }

    public Dictionary<string, object?> ProcessTree(
        ArrayNodeDefinition rootNode,
        IEnumerable<Dictionary<string, object?>> configs)
    {
        var rootName = rootNode.Name;
        object? merged = null;
        var hasAnyConfig = false;

        foreach (var rawConfig in configs)
        {
            object? slice;
            if (rawConfig.TryGetValue(rootName, out var wrapped))
            {
                slice = wrapped;
            }
            else
            {
                slice = rawConfig;
            }

            slice = rootNode.PreNormalize(slice, rootName);

            if (!hasAnyConfig)
            {
                merged = slice;
                hasAnyConfig = true;
            }
            else
            {
                merged = rootNode.Merge(merged, slice, rootName);
            }
        }

        var finalized = rootNode.FinalizeValue(merged, hasAnyConfig, rootName);
        return finalized as Dictionary<string, object?>
               ?? new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
    }
}
