using System.Text;
using Orchestra.Component.Translation.Exception;

namespace Orchestra.Component.Translation.Loader;

public class CsvFileLoader(char delimiter = ';', char enclosure = '"') : FileLoaderBase
{
    protected override IMessageCatalogue LoadFile(string filePath, string locale, string domain)
    {
        var content = File.ReadAllText(filePath, Encoding.UTF8);
        var messages = new Dictionary<string, string>(StringComparer.Ordinal);
        var lineNumber = 0;

        foreach (var row in ParseRows(content))
        {
            lineNumber++;
            if (row.Count == 0 || (row.Count == 1 && string.IsNullOrWhiteSpace(row[0])))
                continue;

            if (row[0].TrimStart().StartsWith('#'))
                continue;

            if (row.Count < 2)
            {
                throw new InvalidResourceException(
                    filePath,
                    $"Invalid CSV translation entry at line {lineNumber} in \"{filePath}\": expected key and translation columns.");
            }

            messages[row[0]] = row[1];
        }

        var catalogue = new MessageCatalogue(locale);
        catalogue.Replace(messages, domain);
        return catalogue;
    }

    private IEnumerable<List<string>> ParseRows(string content)
    {
        var row = new List<string>();
        var field = new StringBuilder();
        var inQuotes = false;

        for (var i = 0; i < content.Length; i++)
        {
            var ch = content[i];
            if (inQuotes)
            {
                if (ch == enclosure)
                {
                    if (i + 1 < content.Length && content[i + 1] == enclosure)
                    {
                        field.Append(enclosure);
                        i++;
                    }
                    else
                    {
                        inQuotes = false;
                    }
                }
                else
                {
                    field.Append(ch);
                }
            }
            else
            {
                if (ch == enclosure && field.Length == 0)
                {
                    inQuotes = true;
                }
                else if (ch == delimiter)
                {
                    row.Add(field.ToString());
                    field.Clear();
                }
                else if (ch == '\r')
                {
                    if (i + 1 < content.Length && content[i + 1] == '\n')
                        i++;
                    row.Add(field.ToString());
                    field.Clear();
                    yield return row;
                    row = new List<string>();
                }
                else if (ch == '\n')
                {
                    row.Add(field.ToString());
                    field.Clear();
                    yield return row;
                    row = new List<string>();
                }
                else
                {
                    field.Append(ch);
                }
            }
        }

        if (field.Length > 0 || row.Count > 0)
        {
            row.Add(field.ToString());
            yield return row;
        }
    }
}
