using System.Text;

namespace Orchestra.Component.HttpFoundation;

public static class HeaderUtils
{
    public static IReadOnlyDictionary<string, string?> ParseParameters(string? headerValue)
    {
        var result = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(headerValue))
            return result;

        foreach (var part in SplitByDelimiter(headerValue, ';'))
        {
            var trimmed = part.Trim();
            if (trimmed.Length == 0)
                continue;

            var eqIdx = trimmed.IndexOf('=');
            if (eqIdx < 0)
            {
                result[trimmed] = null;
            }
            else if (eqIdx > 0)
            {
                var key = trimmed[..eqIdx].Trim();
                var rawVal = trimmed[(eqIdx + 1)..].Trim();
                result[key] = Unquote(rawVal);
            }
        }

        return result;
    }

    public static string Quote(string value)
    {
        var escaped = value.Replace("\\", "\\\\").Replace("\"", "\\\"");
        return $"\"{escaped}\"";
    }

    public static string Unquote(string value)
    {
        if (value.Length >= 2 && value[0] == '"' && value[^1] == '"')
        {
            return value[1..^1].Replace("\\\"", "\"").Replace("\\\\", "\\");
        }
        return value;
    }

    public static string MakeDisposition(ContentDisposition disposition, string filename, string? filenameFallback = null)
    {
        var mode = disposition == ContentDisposition.Inline ? "inline" : "attachment";
        var fallback = SanitizeAscii(filenameFallback ?? filename);
        var encodedUtf8 = Uri.EscapeDataString(filename);
        return $"{mode}; filename=\"{fallback}\"; filename*=UTF-8''{encodedUtf8}";
    }

    private static string SanitizeAscii(string name)
    {
        var sb = new StringBuilder(name.Length);
        foreach (var ch in name)
            sb.Append(ch is >= (char)0x20 and <= (char)0x7E and not '"' and not '\\' ? ch : '_');
        return sb.ToString();
    }

    private static List<string> SplitByDelimiter(string input, char delimiter)
    {
        var parts = new List<string>();
        var inQuotes = false;
        var escapeNext = false;
        var start = 0;

        for (var i = 0; i < input.Length; i++)
        {
            var ch = input[i];
            if (escapeNext)
            {
                escapeNext = false;
                continue;
            }

            if (ch == '\\' && inQuotes)
            {
                escapeNext = true;
            }
            else if (ch == '"')
            {
                inQuotes = !inQuotes;
            }
            else if (ch == delimiter && !inQuotes)
            {
                parts.Add(input[start..i]);
                start = i + 1;
            }
        }

        parts.Add(input[start..]);
        return parts;
    }
}
