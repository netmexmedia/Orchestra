using System.Text;

namespace Orchestra.Component.Translation.Dumper;

public class CsvFileDumper(char delimiter = ';', char enclosure = '"') : FileDumper
{
    protected override string Extension => "csv";

    public override string FormatCatalogue(
        IMessageCatalogue messages,
        string domain,
        IDictionary<string, object?>? options = null)
    {
        var sb = new StringBuilder();
        foreach (var (key, value) in messages.All(domain))
        {
            sb.Append(EscapeCsvField(key)).Append(delimiter).Append(EscapeCsvField(value)).Append('\n');
        }
        return sb.ToString();
    }

    private string EscapeCsvField(string value)
    {
        if (value.Contains(delimiter) || value.Contains(enclosure) || value.Contains('\n') || value.Contains('\r'))
        {
            var escaped = value.Replace(enclosure.ToString(), $"{enclosure}{enclosure}", StringComparison.Ordinal);
            return $"{enclosure}{escaped}{enclosure}";
        }
        return value;
    }
}