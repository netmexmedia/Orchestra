using System.Text;
using System.Text.RegularExpressions;

namespace Orchestra.Component.Routing;

public static partial class RouteCompiler
{
    private static readonly TimeSpan RegexTimeout = TimeSpan.FromSeconds(1);

    // Matches {param} or {param<regex>}
    [GeneratedRegex(@"\{([a-zA-Z_][a-zA-Z0-9_]*)(?:<([^>]+)>)?\}")]
    private static partial Regex PlaceholderRegex();

    public static CompiledRoute Compile(Route route)
    {
        ArgumentNullException.ThrowIfNull(route);

        var seenVariables = new HashSet<string>(StringComparer.Ordinal);

        Regex? hostRegex = null;
        IReadOnlyList<RouteToken> hostTokens = [];
        IReadOnlyList<string> hostVariables = [];

        if (!string.IsNullOrWhiteSpace(route.Host))
        {
            var compiledHost = CompilePattern(
                route.Host,
                route.Requirements,
                route.Defaults,
                seenVariables,
                isHost: true);

            hostRegex = compiledHost.Regex;
            hostTokens = compiledHost.Tokens;
            hostVariables = compiledHost.Variables;
        }

        var compiledPath = CompilePattern(
            route.Path,
            route.Requirements,
            route.Defaults,
            seenVariables,
            isHost: false);

        return new CompiledRoute(
            compiledPath.StaticPrefix,
            compiledPath.Regex,
            compiledPath.Tokens,
            compiledPath.Variables,
            hostRegex,
            hostTokens,
            hostVariables);
    }

    public static (Regex Regex, IReadOnlyList<string> Variables) Compile(
        string path,
        IReadOnlyDictionary<string, string> requirements)
    {
        var compiled = CompilePattern(
            path,
            requirements,
            new Dictionary<string, object?>(),
            new HashSet<string>(StringComparer.Ordinal),
            isHost: false);

        return (compiled.Regex, compiled.Variables);
    }

    private static (string StaticPrefix, Regex Regex, IReadOnlyList<RouteToken> Tokens, IReadOnlyList<string> Variables) CompilePattern(
        string pattern,
        IReadOnlyDictionary<string, string> requirements,
        IReadOnlyDictionary<string, object?> defaults,
        HashSet<string> seenVariables,
        bool isHost)
    {
        var defaultPattern = isHost
            ? RoutingKeys.DefaultHostPlaceholderPattern
            : RoutingKeys.DefaultPlaceholderPattern;

        var separatorChar = isHost ? '.' : '/';
        var tokens = new List<RouteToken>();
        var variables = new List<string>();
        var lastIndex = 0;

        foreach (Match match in PlaceholderRegex().Matches(pattern))
        {
            var literal = pattern[lastIndex..match.Index];
            var varName = match.Groups[1].Value;
            var inlineRegex = match.Groups[2].Success ? match.Groups[2].Value : null;

            if (!seenVariables.Add(varName))
            {
                throw new InvalidOperationException(
                    $"Route pattern \"{pattern}\" cannot reference variable name \"{varName}\" more than once.");
            }

            var rawConstraint = requirements.TryGetValue(varName, out var req)
                ? req
                : inlineRegex ?? defaultPattern;

            var sanitizedConstraint = SanitizeRequirement(rawConstraint);

            // Validate individual requirement regex early
            _ = new Regex(sanitizedConstraint, RegexOptions.CultureInvariant, RegexTimeout);

            if (literal.Length > 0)
            {
                // Split out trailing separator directly preceding the variable so optional segments can omit "/{var}"
                if (literal.Length > 1 && literal[^1] == separatorChar)
                {
                    tokens.Add(new RouteToken(false, string.Empty, literal[..^1]));
                    tokens.Add(new RouteToken(true, separatorChar.ToString(), varName, sanitizedConstraint));
                }
                else if (literal.Length == 1 && literal[0] == separatorChar)
                {
                    tokens.Add(new RouteToken(true, separatorChar.ToString(), varName, sanitizedConstraint));
                }
                else
                {
                    tokens.Add(new RouteToken(false, string.Empty, literal));
                    tokens.Add(new RouteToken(true, string.Empty, varName, sanitizedConstraint));
                }
            }
            else
            {
                tokens.Add(new RouteToken(true, string.Empty, varName, sanitizedConstraint));
            }

            variables.Add(varName);
            lastIndex = match.Index + match.Length;
        }

        if (lastIndex < pattern.Length)
        {
            tokens.Add(new RouteToken(false, string.Empty, pattern[lastIndex..]));
        }

        // Determine which trailing variables are optional (only when preceded by a separator and all subsequent tokens are also optional variables)
        var isOptional = new bool[tokens.Count];
        var canBeOptional = !isHost;

        for (var i = tokens.Count - 1; i >= 0; i--)
        {
            var token = tokens[i];
            if (!token.IsVariable)
            {
                canBeOptional = false;
                continue;
            }

            if (canBeOptional && token.Prefix == "/" && defaults.ContainsKey(token.Value))
            {
                isOptional[i] = true;
            }
            else
            {
                canBeOptional = false;
            }
        }

        // Compute static prefix (text before first variable or optional segment)
        var staticPrefixBuilder = new StringBuilder();
        for (var i = 0; i < tokens.Count; i++)
        {
            var token = tokens[i];
            if (!token.IsVariable)
            {
                staticPrefixBuilder.Append(token.Value);
            }
            else
            {
                if (!isOptional[i] && token.Prefix.Length > 0)
                {
                    staticPrefixBuilder.Append(token.Prefix);
                }
                break;
            }
        }

        var regexBuilder = new StringBuilder("^");
        var openOptionalGroups = 0;

        for (var i = 0; i < tokens.Count; i++)
        {
            var token = tokens[i];
            if (!token.IsVariable)
            {
                regexBuilder.Append(Regex.Escape(token.Value));
                continue;
            }

            if (isOptional[i])
            {
                regexBuilder.Append("(?:");
                regexBuilder.Append(Regex.Escape(token.Prefix));
                regexBuilder.Append($"(?<{token.Value}>{token.Requirement})");
                openOptionalGroups++;
            }
            else
            {
                if (token.Prefix.Length > 0)
                {
                    regexBuilder.Append(Regex.Escape(token.Prefix));
                }
                regexBuilder.Append($"(?<{token.Value}>{token.Requirement})");
            }
        }

        for (var i = 0; i < openOptionalGroups; i++)
        {
            regexBuilder.Append(")?");
        }

        regexBuilder.Append('$');

        var options = RegexOptions.Compiled | RegexOptions.CultureInvariant;
        if (isHost)
        {
            options |= RegexOptions.IgnoreCase;
        }

        var compiledRegex = new Regex(regexBuilder.ToString(), options, RegexTimeout);
        return (staticPrefixBuilder.ToString(), compiledRegex, tokens, variables);
    }

    internal static string SanitizeRequirement(string requirement)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(requirement);

        var cleaned = requirement.Trim();
        if (cleaned.StartsWith('^'))
            cleaned = cleaned[1..];
        if (cleaned.EndsWith('$') && !cleaned.EndsWith(@"\$", StringComparison.Ordinal))
            cleaned = cleaned[..^1];

        return cleaned;
    }
}
