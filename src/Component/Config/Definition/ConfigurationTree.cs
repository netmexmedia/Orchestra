using System.Globalization;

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

        return ResolvePlaceholders(Convert.ToString(val, CultureInfo.InvariantCulture)!);
    }

    public int GetInt(string key, int defaultValue = 0)
        => int.TryParse(GetString(key), NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed)
            ? parsed
            : defaultValue;

    public double GetDouble(string key, double defaultValue = 0.0)
        => double.TryParse(GetString(key), NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed)
            ? parsed
            : defaultValue;

    public bool GetBool(string key, bool defaultValue = false)
    {
        var raw = GetString(key);
        if (raw is null)
            return defaultValue;

        if (bool.TryParse(raw, out var parsed))
            return parsed;

        return raw.Trim().ToLowerInvariant() switch
        {
            "1" or "yes" or "on" => true,
            "0" or "no" or "off" => false,
            _ => defaultValue
        };
    }

    public IReadOnlyList<string> GetStringList(string key)
    {
        if (!root.TryGetValue(key, out var val) || val is not IEnumerable<object?> list)
            return [];

        return list
            .Where(x => x is not null)
            .Select(x => ResolvePlaceholders(Convert.ToString(x, CultureInfo.InvariantCulture)!))
            .ToList();
    }

    internal static string ResolvePlaceholders(string input)
    {
        if (!input.StartsWith(ConfigKeys.EnvPlaceholderPrefix, StringComparison.Ordinal) ||
            !input.EndsWith(ConfigKeys.EnvPlaceholderSuffix, StringComparison.Ordinal))
        {
            return input;
        }

        var inner = input[ConfigKeys.EnvPlaceholderPrefix.Length..^ConfigKeys.EnvPlaceholderSuffix.Length];

        // Support %env(default:fallbackValue:ENV_NAME)% syntax
        if (inner.StartsWith(ConfigKeys.EnvDefaultPrefix, StringComparison.Ordinal))
        {
            var rest = inner[ConfigKeys.EnvDefaultPrefix.Length..];
            var separatorIdx = rest.LastIndexOf(':');
            if (separatorIdx >= 0)
            {
                var fallback = rest[..separatorIdx];
                var envVarName = rest[(separatorIdx + 1)..];
                var envVal = Environment.GetEnvironmentVariable(envVarName);
                return !string.IsNullOrEmpty(envVal) ? envVal : fallback;
            }
        }

        return Environment.GetEnvironmentVariable(inner) ?? string.Empty;
    }
}
