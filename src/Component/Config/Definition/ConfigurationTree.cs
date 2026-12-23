namespace Orchestra.Component.Config.Definition;

public sealed class ConfigurationTree(Dictionary<string, object?> root)
{
    public IReadOnlyDictionary<string, object?> Root => root;

    public ConfigurationTree GetSection(string key)
    {
        if (root.TryGetValue(key, out var val) && val is Dictionary<string, object?> dict)
            return new ConfigurationTree(dict);

        return new ConfigurationTree(new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase));
    }

    public string? GetString(string key, string? defaultValue = null)
    {
        if (!root.TryGetValue(key, out var val) || val is null)
            return defaultValue;

        return ResolvePlaceholders(val.ToString()!);
    }

    public int GetInt(string key, int defaultValue = 0)
        => int.TryParse(GetString(key), out var parsed) ? parsed : defaultValue;

    public bool GetBool(string key, bool defaultValue = false)
        => bool.TryParse(GetString(key), out var parsed) ? parsed : defaultValue;

    public IReadOnlyList<string> GetStringList(string key)
    {
        if (!root.TryGetValue(key, out var val) || val is not IEnumerable<object?> list)
            return [];

        return list.Where(x => x is not null).Select(x => ResolvePlaceholders(x!.ToString()!)).ToList();
    }

    internal static string ResolvePlaceholders(string input)
    {
        if (input.StartsWith(ConfigKeys.EnvPlaceholderPrefix, StringComparison.Ordinal) &&
            input.EndsWith(ConfigKeys.EnvPlaceholderSuffix, StringComparison.Ordinal))
        {
            var envName = input[ConfigKeys.EnvPlaceholderPrefix.Length..^ConfigKeys.EnvPlaceholderSuffix.Length];
            return Environment.GetEnvironmentVariable(envName) ?? string.Empty;
        }
        return input;
    }
}