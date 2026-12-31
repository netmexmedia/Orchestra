using System.Text;
using System.Text.RegularExpressions;

namespace Orchestra.Component.Finder;

public sealed class Gitignore
{
    private static readonly TimeSpan RegexTimeout = TimeSpan.FromSeconds(1);

    private sealed record Rule(Regex Pattern, bool IsNegated, bool DirectoryOnly);

    private readonly List<Rule> _rules;

    private Gitignore(List<Rule> rules)
    {
        _rules = rules;
    }

    public static Gitignore Empty { get; } = new([]);

    public static Gitignore Parse(string content, bool caseInsensitive = false)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            return Empty;
        }

        var rules = new List<Rule>();
        var lines = content.Replace("\r\n", "\n").Split('\n');

        foreach (var rawLine in lines)
        {
            var line = TrimTrailingUnescapedSpaces(rawLine);
            if (line.Length == 0 || line.StartsWith('#'))
            {
                continue;
            }

            var isNegated = false;
            if (line.StartsWith('!'))
            {
                isNegated = true;
                line = line[1..];
            }
            else if (line.StartsWith(@"\#", StringComparison.Ordinal) || line.StartsWith(@"\!", StringComparison.Ordinal))
            {
                line = line[1..];
            }

            if (line.Length == 0)
            {
                continue;
            }

            var directoryOnly = line.EndsWith('/');
            if (directoryOnly)
            {
                line = line.TrimEnd('/');
            }

            if (line.Length == 0)
            {
                continue;
            }

            var anchored = line.StartsWith('/');
            if (anchored)
            {
                line = line[1..];
            }
            else if (line.Contains('/'))
            {
                // Gitignore spec: a slash anywhere except trailing anchors the pattern to the base directory
                anchored = true;
            }

            var regexPattern = BuildRegexPattern(line, anchored);
            var options = RegexOptions.Compiled | RegexOptions.CultureInvariant;
            if (caseInsensitive)
            {
                options |= RegexOptions.IgnoreCase;
            }

            rules.Add(new Rule(new Regex(regexPattern, options, RegexTimeout), isNegated, directoryOnly));
        }

        return new Gitignore(rules);
    }

    public bool IsIgnored(string relativePath, bool isDirectory)
    {
        if (_rules.Count == 0 || string.IsNullOrEmpty(relativePath))
        {
            return false;
        }

        var normalized = SplFileInfo.NormalizeSlashes(relativePath);
        var ignored = false;

        foreach (var rule in _rules)
        {
            if (rule.DirectoryOnly && !isDirectory)
            {
                continue;
            }

            if (rule.Pattern.IsMatch(normalized))
            {
                ignored = !rule.IsNegated;
            }
        }

        return ignored;
    }

    private static string TrimTrailingUnescapedSpaces(string line)
    {
        var end = line.Length;
        while (end > 0 && line[end - 1] == ' ')
        {
            if (end >= 2 && line[end - 2] == '\\')
            {
                break;
            }

            end--;
        }

        return line[..end].Replace(@"\ ", " ");
    }

    private static string BuildRegexPattern(string pattern, bool anchored)
    {
        var sb = new StringBuilder();
        sb.Append(anchored ? "^" : "(?:^|/)");

        for (var i = 0; i < pattern.Length; i++)
        {
            var c = pattern[i];
            if (c == '*')
            {
                if (i + 1 < pattern.Length && pattern[i + 1] == '*')
                {
                    i++;
                    if (i + 1 < pattern.Length && pattern[i + 1] == '/')
                    {
                        i++;
                        sb.Append("(?:.+/)?");
                    }
                    else
                    {
                        sb.Append(".*");
                    }
                }
                else
                {
                    sb.Append("[^/]*");
                }
            }
            else if (c == '?')
            {
                sb.Append("[^/]");
            }
            else if (c == '[')
            {
                var close = pattern.IndexOf(']', i + 1);
                if (close > i)
                {
                    var inner = pattern[(i + 1)..close];
                    if (inner.StartsWith('!'))
                    {
                        inner = "^" + inner[1..];
                    }

                    sb.Append('[').Append(inner).Append(']');
                    i = close;
                }
                else
                {
                    sb.Append(@"\[");
                }
            }
            else if (c == '\\' && i + 1 < pattern.Length)
            {
                i++;
                sb.Append(Regex.Escape(pattern[i].ToString()));
            }
            else
            {
                sb.Append(Regex.Escape(c.ToString()));
            }
        }

        sb.Append("$");
        return sb.ToString();
    }
}
