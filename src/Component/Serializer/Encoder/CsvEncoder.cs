using System.Collections;
using System.Globalization;
using System.Text;
using Orchestra.Contracts.Serializer;
using Orchestra.Contracts.Serializer.Exception;

namespace Orchestra.Component.Serializer.Encoder;

public sealed class CsvEncoder : IEncoder, IDecoder
{
    public const string Format = "csv";
    public const string DelimiterKey = "csv_delimiter";
    public const string EnclosureKey = "csv_enclosure";
    public const string NoHeadersKey = "no_headers";
    public const string HeadersKey = "csv_headers";
    public const string LineEndingKey = "csv_line_ending";

    public bool SupportsEncoding(string format) =>
        string.Equals(format, Format, StringComparison.OrdinalIgnoreCase);

    public bool SupportsDecoding(string format) =>
        string.Equals(format, Format, StringComparison.OrdinalIgnoreCase);

    public string Encode(object? data, string format, SerializationContext? context = null)
    {
        if (!SupportsEncoding(format))
            throw new UnexpectedValueException($"Format \"{format}\" is not supported by {nameof(CsvEncoder)}.");

        if (data is null)
            return string.Empty;

        var delimiter = context?.Get<char>(DelimiterKey, ',') ?? ',';
        var enclosure = context?.Get<char>(EnclosureKey, '"') ?? '"';
        var noHeaders = context?.Get<bool>(NoHeadersKey, false) ?? false;
        var explicitHeaders = context?.Get<IReadOnlyList<string>>(HeadersKey);
        var lineEnding = context?.Get<string>(LineEndingKey) ?? "\n";

        var rows = new List<Dictionary<string, object?>>();

        if (data is IDictionary singleMap)
        {
            rows.Add(ToStringDictionary(singleMap));
        }
        else if (data is IEnumerable seq and not string)
        {
            foreach (var item in seq)
            {
                if (item is IDictionary rowMap)
                    rows.Add(ToStringDictionary(rowMap));
                else
                    rows.Add(new Dictionary<string, object?> { ["value"] = item });
            }
        }
        else
        {
            rows.Add(new Dictionary<string, object?> { ["value"] = data });
        }

        if (rows.Count == 0)
            return string.Empty;

        List<string> headers;
        if (explicitHeaders is { Count: > 0 })
        {
            headers = [.. explicitHeaders];
        }
        else
        {
            headers = [];
            var headerSet = new HashSet<string>(StringComparer.Ordinal);
            foreach (var row in rows)
            {
                foreach (var key in row.Keys)
                {
                    if (headerSet.Add(key))
                        headers.Add(key);
                }
            }
        }

        var sb = new StringBuilder();
        if (!noHeaders)
        {
            sb.Append(string.Join(delimiter, headers.Select(h => EscapeField(h, delimiter, enclosure))));
            sb.Append(lineEnding);
        }

        foreach (var row in rows)
        {
            var cells = headers.Select(h =>
            {
                row.TryGetValue(h, out var val);
                var str = val switch
                {
                    null => string.Empty,
                    bool b => b ? "1" : "0",
                    IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
                    _ => val.ToString() ?? string.Empty
                };
                return EscapeField(str, delimiter, enclosure);
            });

            sb.Append(string.Join(delimiter, cells));
            sb.Append(lineEnding);
        }

        return sb.ToString();
    }

    public object? Decode(string data, string format, SerializationContext? context = null)
    {
        if (!SupportsDecoding(format))
            throw new UnexpectedValueException($"Format \"{format}\" is not supported by {nameof(CsvEncoder)}.");

        if (string.IsNullOrWhiteSpace(data))
            return new List<Dictionary<string, object?>>();

        var delimiter = context?.Get<char>(DelimiterKey, ',') ?? ',';
        var enclosure = context?.Get<char>(EnclosureKey, '"') ?? '"';
        var noHeaders = context?.Get<bool>(NoHeadersKey, false) ?? false;
        var explicitHeaders = context?.Get<IReadOnlyList<string>>(HeadersKey);

        var parsedLines = ParseCsvRows(data, delimiter, enclosure);
        if (parsedLines.Count == 0)
            return new List<Dictionary<string, object?>>();

        List<string> headers;
        int startIndex;

        if (noHeaders)
        {
            headers = explicitHeaders is { Count: > 0 }
                ? [.. explicitHeaders]
                : Enumerable.Range(0, parsedLines[0].Count).Select(i => i.ToString(CultureInfo.InvariantCulture)).ToList();
            startIndex = 0;
        }
        else
        {
            headers = parsedLines[0];
            startIndex = 1;
        }

        var result = new List<Dictionary<string, object?>>();
        for (int i = startIndex; i < parsedLines.Count; i++)
        {
            var line = parsedLines[i];
            var dict = new Dictionary<string, object?>(StringComparer.Ordinal);
            for (int c = 0; c < headers.Count; c++)
            {
                dict[headers[c]] = c < line.Count ? line[c] : null;
            }
            result.Add(dict);
        }

        return result;
    }

    private static Dictionary<string, object?> ToStringDictionary(IDictionary dict)
    {
        var result = new Dictionary<string, object?>(StringComparer.Ordinal);
        foreach (DictionaryEntry entry in dict)
        {
            if (entry.Key is not null)
                result[entry.Key.ToString()!] = entry.Value;
        }
        return result;
    }

    private static string EscapeField(string value, char delimiter, char enclosure)
    {
        bool needsQuotes = value.Contains(delimiter) || value.Contains(enclosure) || value.Contains('\n') || value.Contains('\r');
        if (!needsQuotes)
            return value;

        var escaped = value.Replace(enclosure.ToString(), $"{enclosure}{enclosure}");
        return $"{enclosure}{escaped}{enclosure}";
    }

    private static List<List<string>> ParseCsvRows(string input, char delimiter, char enclosure)
    {
        var rows = new List<List<string>>();
        var currentRow = new List<string>();
        var currentCell = new StringBuilder();
        bool inQuotes = false;

        for (int i = 0; i < input.Length; i++)
        {
            char c = input[i];

            if (inQuotes)
            {
                if (c == enclosure)
                {
                    if (i + 1 < input.Length && input[i + 1] == enclosure)
                    {
                        currentCell.Append(enclosure);
                        i++;
                    }
                    else
                    {
                        inQuotes = false;
                    }
                }
                else
                {
                    currentCell.Append(c);
                }
            }
            else
            {
                if (c == enclosure)
                {
                    inQuotes = true;
                }
                else if (c == delimiter)
                {
                    currentRow.Add(currentCell.ToString());
                    currentCell.Clear();
                }
                else if (c == '\r')
                {
                    if (i + 1 < input.Length && input[i + 1] == '\n')
                        i++;

                    currentRow.Add(currentCell.ToString());
                    currentCell.Clear();
                    rows.Add(currentRow);
                    currentRow = new List<string>();
                }
                else if (c == '\n')
                {
                    currentRow.Add(currentCell.ToString());
                    currentCell.Clear();
                    rows.Add(currentRow);
                    currentRow = new List<string>();
                }
                else
                {
                    currentCell.Append(c);
                }
            }
        }

        if (currentCell.Length > 0 || currentRow.Count > 0)
        {
            currentRow.Add(currentCell.ToString());
            rows.Add(currentRow);
        }

        return rows;
    }
}
