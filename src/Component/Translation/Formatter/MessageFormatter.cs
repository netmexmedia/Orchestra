using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Orchestra.Component.Translation.Exception;

namespace Orchestra.Component.Translation.Formatter;

public partial class MessageFormatter : IMessageFormatter
{
    [GeneratedRegex(@"^(?<interval>(\{[\d\s,\-\+\.]+\}|[\[\]][\-\+\d\.\sInf]*,[\-\+\d\.\sInf]*[\[\]]))\s*(?<text>.*)$", RegexOptions.Singleline | RegexOptions.CultureInvariant)]
    private static partial Regex IntervalPrefixRegex();

    public string Format(string message, string locale, IDictionary<string, object?>? parameters = null)
    {
        ArgumentNullException.ThrowIfNull(message);
        var activeLocale = string.IsNullOrWhiteSpace(locale) ? TranslationConstants.DefaultLocale : locale;
        var culture = ResolveCulture(activeLocale);

        var result = message.Contains('{') && parameters is not null
            ? EvaluateIcuBlocks(message, activeLocale, culture, parameters)
            : message;

        if (result.Contains('|') && TryGetNumericParameter(parameters, "count", out var countValue))
        {
            result = SelectSymfonyPluralForm(result, countValue, activeLocale);
        }

        if (parameters is not null && parameters.Count > 0)
        {
            result = ReplaceTokensSinglePass(result, parameters, culture);
        }

        return result;
    }

    private static string ReplaceTokensSinglePass(
        string template,
        IDictionary<string, object?> parameters,
        CultureInfo culture)
    {
        var replacements = new Dictionary<string, string>(parameters.Count, StringComparer.Ordinal);
        foreach (var (key, value) in parameters)
        {
            if (string.IsNullOrEmpty(key))
                continue;

            var token = key.Length > 2 &&
                        key.StartsWith(TranslationConstants.ParameterWrapper) &&
                        key.EndsWith(TranslationConstants.ParameterWrapper)
                ? key
                : $"{TranslationConstants.ParameterWrapper}{key}{TranslationConstants.ParameterWrapper}";

            replacements[token] = FormatValue(value, culture);
        }

        if (replacements.Count == 0)
            return template;

        var orderedTokens = replacements.Keys.OrderByDescending(k => k.Length).Select(Regex.Escape);
        var pattern = string.Join("|", orderedTokens);
        return Regex.Replace(
            template,
            pattern,
            match => replacements[match.Value],
            RegexOptions.CultureInvariant);
    }

    private static string FormatValue(object? value, CultureInfo culture) => value switch
    {
        null => string.Empty,
        string s => s,
        IFormattable f => f.ToString(null, culture),
        _ => value.ToString() ?? string.Empty
    };

    private static string SelectSymfonyPluralForm(string message, double count, string locale)
    {
        var parts = SplitUnescapedPipes(message);
        if (parts.Count <= 1)
            return message;

        var standardParts = new List<string>();
        foreach (var rawPart in parts)
        {
            var trimmed = rawPart.TrimStart();
            var match = IntervalPrefixRegex().Match(trimmed);
            if (match.Success)
            {
                var interval = match.Groups["interval"].Value;
                if (MatchesInterval(interval, count))
                {
                    return match.Groups["text"].Value;
                }
            }
            else
            {
                standardParts.Add(rawPart);
            }
        }

        if (standardParts.Count == 0)
            return parts[^1];

        var index = PluralizationRules.Get(count, locale);
        if (index >= standardParts.Count)
            index = standardParts.Count - 1;

        return standardParts[index];
    }

    private static List<string> SplitUnescapedPipes(string input)
    {
        var parts = new List<string>();
        var current = new StringBuilder();
        var braceDepth = 0;

        for (var i = 0; i < input.Length; i++)
        {
            var ch = input[i];
            if (ch == '\\' && i + 1 < input.Length && input[i + 1] == '|')
            {
                current.Append('|');
                i++;
                continue;
            }

            if (ch == '{') braceDepth++;
            else if (ch == '}' && braceDepth > 0) braceDepth--;

            if (ch == '|' && braceDepth == 0)
            {
                parts.Add(current.ToString());
                current.Clear();
            }
            else
            {
                current.Append(ch);
            }
        }

        parts.Add(current.ToString());
        return parts;
    }

    private static bool MatchesInterval(string interval, double number)
    {
        // Set notation: {0} or {1,2,3}
        if (interval.StartsWith('{') && interval.EndsWith('}'))
        {
            var inner = interval[1..^1];
            foreach (var item in inner.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                if (double.TryParse(item, NumberStyles.Float, CultureInfo.InvariantCulture, out var exact) &&
                    Math.Abs(exact - number) < 1e-9)
                {
                    return true;
                }
            }
            return false;
        }

        if ((interval.StartsWith('[') || interval.StartsWith(']')) &&
            (interval.EndsWith('[') || interval.EndsWith(']')))
        {
            var leftInclusive = interval[0] == '[';
            var rightInclusive = interval[^1] == ']';
            var commaIndex = interval.IndexOf(',');
            if (commaIndex <= 0)
                return false;

            var leftStr = interval[1..commaIndex].Trim();
            var rightStr = interval[(commaIndex + 1)..^1].Trim();

            var leftBound = ParseBound(leftStr, isLower: true);
            var rightBound = ParseBound(rightStr, isLower: false);

            var leftOk = leftInclusive ? number >= leftBound : number > leftBound;
            var rightOk = rightInclusive ? number <= rightBound : number < rightBound;
            return leftOk && rightOk;
        }

        return false;
    }

    private static double ParseBound(string token, bool isLower)
    {
        if (string.IsNullOrEmpty(token))
            return isLower ? double.NegativeInfinity : double.PositiveInfinity;

        if (token.Equals("-Inf", StringComparison.OrdinalIgnoreCase) || token.Equals("-∞", StringComparison.Ordinal))
            return double.NegativeInfinity;

        if (token.Equals("Inf", StringComparison.OrdinalIgnoreCase) ||
            token.Equals("+Inf", StringComparison.OrdinalIgnoreCase) ||
            token.Equals("∞", StringComparison.Ordinal))
            return double.PositiveInfinity;

        if (double.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed))
            return parsed;

        throw new InvalidArgumentException($"Invalid pluralization interval bound \"{token}\".");
    }

    private static string EvaluateIcuBlocks(
        string message,
        string locale,
        CultureInfo culture,
        IDictionary<string, object?> parameters)
    {
        var sb = new StringBuilder(message.Length);
        var i = 0;

        while (i < message.Length)
        {
            if (message[i] == '{')
            {
                var closeIdx = FindMatchingBrace(message, i);
                if (closeIdx > i)
                {
                    var inner = message[(i + 1)..closeIdx];
                    if (TryEvaluateIcuExpression(inner, locale, culture, parameters, out var evaluated))
                    {
                        sb.Append(evaluated);
                        i = closeIdx + 1;
                        continue;
                    }
                }
            }

            sb.Append(message[i]);
            i++;
        }

        return sb.ToString();
    }

    private static bool TryEvaluateIcuExpression(
        string inner,
        string locale,
        CultureInfo culture,
        IDictionary<string, object?> parameters,
        out string result)
    {
        result = string.Empty;
        var firstComma = inner.IndexOf(',');
        if (firstComma < 0)
        {
            var varOnly = inner.Trim();
            if (TryGetParameter(parameters, varOnly, out var simpleVal))
            {
                result = FormatValue(simpleVal, culture);
                return true;
            }
            return false;
        }

        var varName = inner[..firstComma].Trim();
        var rest = inner[(firstComma + 1)..];
        var secondComma = rest.IndexOf(',');
        if (secondComma < 0)
            return false;

        var formatType = rest[..secondComma].Trim().ToLowerInvariant();
        var optionsBody = rest[(secondComma + 1)..].Trim();

        if (formatType == "plural")
        {
            if (!TryGetNumericParameter(parameters, varName, out var numVal))
                return false;

            var branches = ParseIcuBranches(optionsBody);
            var exactKey = $"={numVal.ToString(CultureInfo.InvariantCulture)}";
            var category = PluralizationRules.GetCldrCategory(numVal, locale);

            if (!branches.TryGetValue(exactKey, out var chosen) &&
                !branches.TryGetValue(category, out chosen) &&
                !branches.TryGetValue("other", out chosen))
            {
                return false;
            }

            var formattedNum = FormatValue(numVal, culture);
            chosen = chosen.Replace("#", formattedNum, StringComparison.Ordinal);
            result = EvaluateIcuBlocks(chosen, locale, culture, parameters);
            return true;
        }

        if (formatType == "select")
        {
            if (!TryGetParameter(parameters, varName, out var rawVal))
                return false;

            var key = FormatValue(rawVal, culture);
            var branches = ParseIcuBranches(optionsBody);
            if (!branches.TryGetValue(key, out var chosen) &&
                !branches.TryGetValue("other", out chosen))
            {
                return false;
            }

            result = EvaluateIcuBlocks(chosen, locale, culture, parameters);
            return true;
        }

        return false;
    }

    private static Dictionary<string, string> ParseIcuBranches(string body)
    {
        var branches = new Dictionary<string, string>(StringComparer.Ordinal);
        var i = 0;
        while (i < body.Length)
        {
            while (i < body.Length && char.IsWhiteSpace(body[i])) i++;
            if (i >= body.Length) break;

            var keyStart = i;
            while (i < body.Length && !char.IsWhiteSpace(body[i]) && body[i] != '{') i++;
            var key = body[keyStart..i].Trim();

            while (i < body.Length && char.IsWhiteSpace(body[i])) i++;
            if (i >= body.Length || body[i] != '{') break;

            var closeBrace = FindMatchingBrace(body, i);
            if (closeBrace < 0) break;

            var value = body[(i + 1)..closeBrace];
            if (!string.IsNullOrEmpty(key))
            {
                branches[key] = value;
            }

            i = closeBrace + 1;
        }

        return branches;
    }

    private static int FindMatchingBrace(string text, int openIndex)
    {
        var depth = 0;
        for (var i = openIndex; i < text.Length; i++)
        {
            if (text[i] == '{') depth++;
            else if (text[i] == '}')
            {
                depth--;
                if (depth == 0)
                    return i;
            }
        }
        return -1;
    }

    private static bool TryGetParameter(IDictionary<string, object?>? parameters, string name, out object? value)
    {
        value = null;
        if (parameters is null)
            return false;

        if (parameters.TryGetValue(name, out value))
            return true;

        var wrapped = $"{TranslationConstants.ParameterWrapper}{name}{TranslationConstants.ParameterWrapper}";
        return parameters.TryGetValue(wrapped, out value);
    }

    private static bool TryGetNumericParameter(IDictionary<string, object?>? parameters, string name, out double number)
    {
        number = 0;
        if (!TryGetParameter(parameters, name, out var raw) || raw is null)
            return false;

        switch (raw)
        {
            case double d: number = d; return true;
            case float f: number = f; return true;
            case int i: number = i; return true;
            case long l: number = l; return true;
            case decimal m: number = (double)m; return true;
            case short s: number = s; return true;
            case byte b: number = b; return true;
            case IConvertible c:
                try
                {
                    number = c.ToDouble(CultureInfo.InvariantCulture);
                    return true;
                }
                catch
                {
                    return false;
                }
            default:
                return double.TryParse(raw.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out number);
        }
    }

    private static CultureInfo ResolveCulture(string locale)
    {
        try
        {
            return CultureInfo.GetCultureInfo(locale.Replace('_', '-'));
        }
        catch (CultureNotFoundException)
        {
            return CultureInfo.InvariantCulture;
        }
    }
}
