using System.Globalization;
using System.Text;
using Orchestra.Contracts.Broadcast;

namespace Orchestra.Component.Broadcast.Sse;

public static class SseEventFormatter
{
    public static string FormatUpdate(Update update)
    {
        ArgumentNullException.ThrowIfNull(update);

        var sb = new StringBuilder();

        if (!string.IsNullOrEmpty(update.Id))
            sb.Append("id: ").Append(SanitizeFieldValue(update.Id)).Append('\n');

        if (!string.IsNullOrEmpty(update.Type))
            sb.Append("event: ").Append(SanitizeFieldValue(update.Type)).Append('\n');

        if (update.Retry is { } retry)
            sb.Append("retry: ").Append(retry.ToString(CultureInfo.InvariantCulture)).Append('\n');

        var normalizedData = update.Data
            .Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace('\r', '\n');

        var lines = normalizedData.Split('\n');
        foreach (var line in lines)
        {
            sb.Append("data: ").Append(line.Replace("\0", string.Empty, StringComparison.Ordinal)).Append('\n');
        }

        sb.Append('\n');
        return sb.ToString();
    }

    public static string FormatComment(string comment)
    {
        var sanitized = SanitizeFieldValue(comment ?? string.Empty);
        return $": {sanitized}\n\n";
    }

    public static string SanitizeFieldValue(string value)
    {
        return value
            .Replace("\r", string.Empty, StringComparison.Ordinal)
            .Replace("\n", string.Empty, StringComparison.Ordinal)
            .Replace("\0", string.Empty, StringComparison.Ordinal);
    }
}