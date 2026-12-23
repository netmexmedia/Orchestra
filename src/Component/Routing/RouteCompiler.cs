using System.Text;
using System.Text.RegularExpressions;

namespace Orchestra.Component.Routing;

public static partial class RouteCompiler
{
    // Matches {param} or {param<regex>}
    [GeneratedRegex(@"\{([a-zA-Z_][a-zA-Z0-9_]*)(?:<([^>]+)>)?\}")]
    private static partial Regex PlaceholderRegex();

    public static (Regex Regex, IReadOnlyList<string> Variables) Compile(
        string path,
        IReadOnlyDictionary<string, string> requirements)
    {
        var variables = new List<string>();
        var patternBuilder = new StringBuilder("^");
        var lastIndex = 0;

        foreach (Match match in PlaceholderRegex().Matches(path))
        {
            // Escape literal path text before placeholder
            var literal = path[lastIndex..match.Index];
            patternBuilder.Append(Regex.Escape(literal));

            var varName = match.Groups[1].Value;
            var inlineRegex = match.Groups[2].Success ? match.Groups[2].Value : null;

            // Priority: explicit Requirements dict -> inline <regex> -> default [^/]+
            var constraint = requirements.TryGetValue(varName, out var req)
                ? req
                : inlineRegex ?? "[^/]+";

            variables.Add(varName);
            patternBuilder.Append($"(?<{varName}>{constraint})");

            lastIndex = match.Index + match.Length;
        }

        // Append any remaining literal suffix
        patternBuilder.Append(Regex.Escape(path[lastIndex..]));
        patternBuilder.Append('$');

        var compiled = new Regex(patternBuilder.ToString(), RegexOptions.Compiled);
        return (compiled, variables);
    }
}