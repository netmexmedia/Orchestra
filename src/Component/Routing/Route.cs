using System.Text.RegularExpressions;

namespace Orchestra.Component.Routing;

public class Route
{
    public string Name { get; }
    public string Path { get; }
    public IReadOnlyList<string> Methods { get; }
    public IReadOnlyDictionary<string, object?> Defaults { get; }
    public IReadOnlyDictionary<string, string> Requirements { get; }
    public Regex CompiledRegex { get; }
    public IReadOnlyList<string> VariableNames { get; }

    public Route(
        string name,
        string path,
        IEnumerable<string>? methods = null,
        IDictionary<string, object?>? defaults = null,
        IDictionary<string, string>? requirements = null)
    {
        Name = name;
        Path = "/" + path.Trim('/');
        Methods = methods?.Select(m => m.ToUpperInvariant()).ToArray() ?? [];
        Defaults = defaults is not null ? new Dictionary<string, object?>(defaults) : new Dictionary<string, object?>();
        Requirements = requirements is not null ? new Dictionary<string, string>(requirements) : new Dictionary<string, string>();

        var (regex, variables) = RouteCompiler.Compile(Path, Requirements);
        CompiledRegex = regex;
        VariableNames = variables;
    }
}