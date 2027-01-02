namespace Orchestra.Contracts.Routing.Attribute;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true, Inherited = false)]
public sealed class RouteAttribute(
    string path,
    string? name = null,
    string[]? methods = null,
    string[]? schemes = null,
    string? host = null,
    int priority = 0) : System.Attribute
{
    public string Path { get; } = path ?? throw new ArgumentNullException(nameof(path));
    public string? Name { get; } = name;
    public string[] Methods { get; } = methods ?? [];
    public string[] Schemes { get; } = schemes ?? [];
    public string? Host { get; } = host;
    public int Priority { get; } = priority;

    public string[] Requirements { get; set; } = [];

    public string[] Defaults { get; set; } = [];

    public IReadOnlyDictionary<string, string> ParseRequirements()
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var entry in Requirements)
        {
            var sep = entry.IndexOf('=');
            if (sep <= 0)
                throw new FormatException($"Invalid route requirement '{entry}' on route '{Name ?? Path}'. Expected 'key=regex'.");

            result[entry[..sep].Trim()] = entry[(sep + 1)..];
        }
        return result;
    }

    public IReadOnlyDictionary<string, object?> ParseDefaults()
    {
        var result = new Dictionary<string, object?>(StringComparer.Ordinal);
        foreach (var entry in Defaults)
        {
            var sep = entry.IndexOf('=');
            if (sep <= 0)
                throw new FormatException($"Invalid route default '{entry}' on route '{Name ?? Path}'. Expected 'key=value'.");

            result[entry[..sep].Trim()] = entry[(sep + 1)..];
        }
        return result;
    }
}
