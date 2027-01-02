using System.Text;

namespace Orchestra.Component.Translation.Dumper;

public class PoFileDumper : FileDumper
{
    protected override string Extension => "po";

    public override string FormatCatalogue(
        IMessageCatalogue messages,
        string domain,
        IDictionary<string, object?>? options = null)
    {
        var sb = new StringBuilder();
        sb.AppendLine("msgid \"\"");
        sb.AppendLine("msgstr \"\"");
        sb.AppendLine("\"Content-Type: text/plain; charset=UTF-8\\n\"");
        sb.AppendLine("\"Content-Transfer-Encoding: 8bit\\n\"");
        sb.AppendLine($"\"Language: {messages.Locale}\\n\"");

        foreach (var (key, value) in messages.All(domain))
        {
            sb.AppendLine();
            sb.AppendLine($"msgid \"{EscapePoString(key)}\"");
            sb.AppendLine($"msgstr \"{EscapePoString(value)}\"");
        }

        return sb.ToString();
    }

    private static string EscapePoString(string value) => value
        .Replace("\\", "\\\\", StringComparison.Ordinal)
        .Replace("\"", "\\\"", StringComparison.Ordinal)
        .Replace("\r", "\\r", StringComparison.Ordinal)
        .Replace("\n", "\\n", StringComparison.Ordinal)
        .Replace("\t", "\\t", StringComparison.Ordinal);
}