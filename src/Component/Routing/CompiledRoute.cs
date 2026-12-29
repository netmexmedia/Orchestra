using System.Text.RegularExpressions;

namespace Orchestra.Component.Routing;

public sealed record RouteToken(
    bool IsVariable,
    string Prefix,
    string Value,
    string? Requirement = null);

public sealed class CompiledRoute(
    string staticPrefix,
    Regex regex,
    IReadOnlyList<RouteToken> tokens,
    IReadOnlyList<string> pathVariables,
    Regex? hostRegex = null,
    IReadOnlyList<RouteToken>? hostTokens = null,
    IReadOnlyList<string>? hostVariables = null)
{
    public string StaticPrefix { get; } = staticPrefix;
    public Regex Regex { get; } = regex;
    public IReadOnlyList<RouteToken> Tokens { get; } = tokens;
    public IReadOnlyList<string> PathVariables { get; } = pathVariables;
    public Regex? HostRegex { get; } = hostRegex;
    public IReadOnlyList<RouteToken> HostTokens { get; } = hostTokens ?? [];
    public IReadOnlyList<string> HostVariables { get; } = hostVariables ?? [];

    public IReadOnlyList<string> Variables { get; } = hostVariables is { Count: > 0 }
        ? [.. hostVariables, .. pathVariables]
        : pathVariables;
}