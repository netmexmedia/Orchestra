namespace Orchestra.Component.Routing.Attribute;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public class RouteAttribute(string path, string? name = null, string[]? methods = null) : System.Attribute
{
    public string Path { get; } = path;
    public string? Name { get; } = name;
    public string[] Methods { get; } = methods ?? [];
    public Dictionary<string, string> Requirements { get; set; } = new();
    public Dictionary<string, object?> Defaults { get; set; } = new();
}