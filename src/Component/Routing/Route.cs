using System.Text.RegularExpressions;

namespace Orchestra.Component.Routing;

public class Route
{
    private string _path;
    private string? _host;
    private List<string> _methods;
    private List<string> _schemes;
    private Dictionary<string, object?> _defaults;
    private Dictionary<string, string> _requirements;
    private Dictionary<string, object?> _options;
    private int _priority;
    private CompiledRoute? _compiled;

    public string Name { get; }

    public string Path
    {
        get => _path;
        set
        {
            _path = NormalizePath(value);
            _compiled = null;
        }
    }

    public string? Host
    {
        get => _host;
        set
        {
            _host = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
            _compiled = null;
        }
    }

    public IReadOnlyList<string> Methods => _methods;
    public IReadOnlyList<string> Schemes => _schemes;
    public IReadOnlyDictionary<string, object?> Defaults => _defaults;
    public IReadOnlyDictionary<string, string> Requirements => _requirements;
    public IReadOnlyDictionary<string, object?> Options => _options;

    public int Priority
    {
        get => _priority;
        set => _priority = value;
    }

    public Regex CompiledRegex => Compile().Regex;
    public IReadOnlyList<string> VariableNames => Compile().Variables;

    public Route(
        string name,
        string path,
        IEnumerable<string>? methods = null,
        IDictionary<string, object?>? defaults = null,
        IDictionary<string, string>? requirements = null,
        IEnumerable<string>? schemes = null,
        string? host = null,
        IDictionary<string, object?>? options = null,
        int priority = 0)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(path);

        Name = name;
        _path = NormalizePath(path);
        _host = string.IsNullOrWhiteSpace(host) ? null : host.Trim();
        _methods = NormalizeMethods(methods);
        _schemes = NormalizeSchemes(schemes);
        _defaults = defaults is not null
            ? new Dictionary<string, object?>(defaults, StringComparer.Ordinal)
            : new Dictionary<string, object?>(StringComparer.Ordinal);
        _requirements = new Dictionary<string, string>(StringComparer.Ordinal);
        _options = options is not null
            ? new Dictionary<string, object?>(options, StringComparer.Ordinal)
            : new Dictionary<string, object?>(StringComparer.Ordinal);
        _priority = priority;

        if (requirements is not null)
        {
            AddRequirements(requirements);
        }
    }

    public CompiledRoute Compile()
    {
        var existing = Volatile.Read(ref _compiled);
        if (existing is not null)
            return existing;

        var newlyCompiled = RouteCompiler.Compile(this);
        Volatile.Write(ref _compiled, newlyCompiled);
        return newlyCompiled;
    }

    public Route SetMethods(IEnumerable<string>? methods)
    {
        _methods = NormalizeMethods(methods);
        return this;
    }

    public Route SetSchemes(IEnumerable<string>? schemes)
    {
        _schemes = NormalizeSchemes(schemes);
        return this;
    }

    public Route SetDefault(string name, object? value)
    {
        _defaults[name] = value;
        _compiled = null;
        return this;
    }

    public Route AddDefaults(IDictionary<string, object?> defaults)
    {
        foreach (var (k, v) in defaults)
            _defaults[k] = v;
        _compiled = null;
        return this;
    }

    public bool HasDefault(string name) => _defaults.ContainsKey(name);

    public object? GetDefault(string name) => _defaults.GetValueOrDefault(name);

    public Route SetRequirement(string name, string regex)
    {
        _requirements[name] = RouteCompiler.SanitizeRequirement(regex);
        _compiled = null;
        return this;
    }

    public Route AddRequirements(IDictionary<string, string> requirements)
    {
        foreach (var (k, v) in requirements)
            _requirements[k] = RouteCompiler.SanitizeRequirement(v);
        _compiled = null;
        return this;
    }

    public bool HasRequirement(string name) => _requirements.ContainsKey(name);

    public string? GetRequirement(string name) => _requirements.GetValueOrDefault(name);

    public Route SetOption(string name, object? value)
    {
        _options[name] = value;
        return this;
    }

    public object? GetOption(string name) => _options.GetValueOrDefault(name);

    private static string NormalizePath(string path)
    {
        var trimmed = path.Trim();
        if (string.IsNullOrEmpty(trimmed) || trimmed == "/")
            return "/";

        return trimmed.StartsWith('/') ? trimmed : "/" + trimmed;
    }

    private static List<string> NormalizeMethods(IEnumerable<string>? methods) =>
        methods is null
            ? []
            : methods
                .Where(m => !string.IsNullOrWhiteSpace(m))
                .Select(m => m.Trim().ToUpperInvariant())
                .Distinct(StringComparer.Ordinal)
                .ToList();

    private static List<string> NormalizeSchemes(IEnumerable<string>? schemes) =>
        schemes is null
            ? []
            : schemes
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .Select(s => s.Trim().ToLowerInvariant())
                .Distinct(StringComparer.Ordinal)
                .ToList();
}
