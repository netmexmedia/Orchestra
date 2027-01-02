using System.Text;

namespace Orchestra.Component.Translation.Loader;

public class PoFileLoader : FileLoaderBase
{
    protected override IMessageCatalogue LoadFile(string filePath, string locale, string domain)
    {
        var lines = File.ReadAllLines(filePath, Encoding.UTF8);
        var messages = new Dictionary<string, string>(StringComparer.Ordinal);

        string? currentMsgId = null;
        string? currentMsgIdPlural = null;
        string? currentMsgStr = null;
        var pluralForms = new SortedDictionary<int, string>();
        var activeSection = string.Empty;

        void FlushEntry()
        {
            if (string.IsNullOrEmpty(currentMsgId))
                return;

            if (pluralForms.Count > 0)
            {
                messages[currentMsgId] = string.Join('|', pluralForms.Values);
            }
            else if (currentMsgStr is not null)
            {
                messages[currentMsgId] = currentMsgStr;
            }
        }

        foreach (var rawLine in lines)
        {
            var line = rawLine.Trim();
            if (line.Length == 0)
            {
                FlushEntry();
                currentMsgId = null;
                currentMsgIdPlural = null;
                currentMsgStr = null;
                pluralForms.Clear();
                activeSection = string.Empty;
                continue;
            }

            if (line.StartsWith('#'))
                continue;

            if (line.StartsWith("msgid_plural ", StringComparison.Ordinal))
            {
                currentMsgIdPlural = UnquotePoString(line["msgid_plural ".Length..]);
                activeSection = "msgid_plural";
            }
            else if (line.StartsWith("msgid ", StringComparison.Ordinal))
            {
                FlushEntry();
                currentMsgId = UnquotePoString(line["msgid ".Length..]);
                currentMsgIdPlural = null;
                currentMsgStr = null;
                pluralForms.Clear();
                activeSection = "msgid";
            }
            else if (line.StartsWith("msgstr[", StringComparison.Ordinal))
            {
                var closeBracket = line.IndexOf(']');
                if (closeBracket > 7 && int.TryParse(line[7..closeBracket], out var idx))
                {
                    var textStart = line.IndexOf('"', closeBracket);
                    pluralForms[idx] = textStart >= 0 ? UnquotePoString(line[textStart..]) : string.Empty;
                    activeSection = $"msgstr[{idx}]";
                }
            }
            else if (line.StartsWith("msgstr ", StringComparison.Ordinal))
            {
                currentMsgStr = UnquotePoString(line["msgstr ".Length..]);
                activeSection = "msgstr";
            }
            else if (line.StartsWith('"'))
            {
                var continuation = UnquotePoString(line);
                if (activeSection == "msgid")
                    currentMsgId = (currentMsgId ?? string.Empty) + continuation;
                else if (activeSection == "msgid_plural")
                    currentMsgIdPlural = (currentMsgIdPlural ?? string.Empty) + continuation;
                else if (activeSection == "msgstr")
                    currentMsgStr = (currentMsgStr ?? string.Empty) + continuation;
                else if (activeSection.StartsWith("msgstr[", StringComparison.Ordinal) &&
                         int.TryParse(activeSection[7..^1], out var idx))
                    pluralForms[idx] = pluralForms.GetValueOrDefault(idx, string.Empty) + continuation;
            }
        }

        FlushEntry();

        var catalogue = new MessageCatalogue(locale);
        catalogue.Replace(messages, domain);
        return catalogue;
    }

    private static string UnquotePoString(string quoted)
    {
        var trimmed = quoted.Trim();
        if (trimmed.Length >= 2 && trimmed.StartsWith('"') && trimmed.EndsWith('"'))
            trimmed = trimmed[1..^1];

        return trimmed
            .Replace("\\n", "\n", StringComparison.Ordinal)
            .Replace("\\r", "\r", StringComparison.Ordinal)
            .Replace("\\t", "\t", StringComparison.Ordinal)
            .Replace("\\\"", "\"", StringComparison.Ordinal)
            .Replace("\\\\", "\\", StringComparison.Ordinal);
    }
}
