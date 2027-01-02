using System.Text;
using System.Text.RegularExpressions;

namespace Orchestra.Component.Finder;

public static class Glob
{
    private static readonly TimeSpan RegexTimeout = TimeSpan.FromSeconds(1);

    public static Regex ToRegex(
        string glob,
        bool strictLeadingDot = true,
        bool strictWildcardSlash = true,
        bool caseInsensitive = false)
    {
        ArgumentNullException.ThrowIfNull(glob);

        var pattern = ToRegexPattern(glob, strictLeadingDot, strictWildcardSlash);
        var options = RegexOptions.Compiled | RegexOptions.CultureInvariant;
        if (caseInsensitive)
        {
            options |= RegexOptions.IgnoreCase;
        }

        return new Regex(pattern, options, RegexTimeout);
    }

    public static string ToRegexPattern(
        string glob,
        bool strictLeadingDot = true,
        bool strictWildcardSlash = true)
    {
        ArgumentNullException.ThrowIfNull(glob);

        var firstByte = true;
        var escaping = false;
        var inCurlies = 0;
        var sb = new StringBuilder("^");

        var length = glob.Length;
        for (var i = 0; i < length; i++)
        {
            var car = glob[i];

            if (firstByte)
            {
                if (strictLeadingDot && car != '.')
                {
                    sb.Append(@"(?=[^\.])");
                }

                firstByte = false;
            }

            if (car == '/')
            {
                firstByte = true;
            }

            if (car is '.' or '(' or ')' or '|' or '+' or '^' or '$' or '@' or '%')
            {
                sb.Append('\\').Append(car);
            }
            else if (car == '*')
            {
                if (escaping)
                {
                    sb.Append(@"\*");
                }
                else if (!strictWildcardSlash)
                {
                    sb.Append(".*");
                }
                else if (i + 1 < length && glob[i + 1] == '*')
                {
                    // Handle ** recursive glob
                    sb.Append(".*");
                    i++;
                    if (i + 1 < length && glob[i + 1] == '/')
                    {
                        sb.Append("(?:/)?");
                        i++;
                        firstByte = true;
                    }
                }
                else
                {
                    sb.Append("[^/]*");
                }
            }
            else if (car == '?')
            {
                if (escaping)
                {
                    sb.Append(@"\?");
                }
                else
                {
                    sb.Append(strictWildcardSlash ? "[^/]" : ".");
                }
            }
            else if (car == '{')
            {
                if (escaping)
                {
                    sb.Append(@"\{");
                }
                else
                {
                    sb.Append("(?:");
                    inCurlies++;
                }
            }
            else if (car == '}' && inCurlies > 0)
            {
                if (escaping)
                {
                    sb.Append(@"\}").Append("");
                }
                else
                {
                    sb.Append(')');
                    inCurlies--;
                }
            }
            else if (car == ',' && inCurlies > 0)
            {
                sb.Append(escaping ? "," : "|");
            }
            else if (car == '[')
            {
                if (escaping)
                {
                    sb.Append(@"\[");
                }
                else
                {
                    // Copy character class verbatim until closing ']'
                    var closeIdx = FindClosingBracket(glob, i + 1);
                    if (closeIdx > i)
                    {
                        var inner = glob[(i + 1)..closeIdx];
                        if (inner.StartsWith('!'))
                        {
                            inner = "^" + inner[1..];
                        }

                        sb.Append('[').Append(inner).Append(']');
                        i = closeIdx;
                    }
                    else
                    {
                        sb.Append(@"\[");
                    }
                }
            }
            else if (car == '\\')
            {
                if (escaping)
                {
                    sb.Append(@"\\");
                    escaping = false;
                }
                else
                {
                    escaping = true;
                }

                continue;
            }
            else
            {
                sb.Append(car);
            }

            escaping = false;
        }

        while (inCurlies > 0)
        {
            sb.Append(')');
            inCurlies--;
        }

        sb.Append('$');
        return sb.ToString();
    }

    private static int FindClosingBracket(string glob, int startIndex)
    {
        for (var i = startIndex; i < glob.Length; i++)
        {
            if (glob[i] == '\\')
            {
                i++;
                continue;
            }

            if (glob[i] == ']' && i > startIndex)
            {
                return i;
            }
        }

        return -1;
    }
}
