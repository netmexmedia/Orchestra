using Orchestra.Contracts.Console;

namespace Orchestra.Component.Console.Helper;

public class Table(IOutput output)
{
    private IReadOnlyList<string> _headers = [];
    private readonly List<object> _rows = [];
    private readonly Dictionary<int, int> _columnWidths = [];
    private string? _headerTitle;
    private string? _footerTitle;
    private bool _horizontal;

    public Table SetHeaders(IReadOnlyList<string> headers)
    {
        _headers = headers;
        return this;
    }

    public Table SetRows(IEnumerable<IReadOnlyList<string>> rows)
    {
        _rows.Clear();
        foreach (var row in rows)
            _rows.Add(row);
        return this;
    }

    public Table AddRow(IReadOnlyList<string> row)
    {
        _rows.Add(row);
        return this;
    }

    public Table AddSeparator()
    {
        _rows.Add(new TableSeparator());
        return this;
    }

    public Table SetColumnWidth(int columnIndex, int width)
    {
        _columnWidths[columnIndex] = width;
        return this;
    }

    public Table SetHeaderTitle(string? title)
    {
        _headerTitle = title;
        return this;
    }

    public Table SetFooterTitle(string? title)
    {
        _footerTitle = title;
        return this;
    }

    public Table SetHorizontal(bool horizontal = true)
    {
        _horizontal = horizontal;
        return this;
    }

    public void Render()
    {
        var dataRows = _rows.OfType<IReadOnlyList<string>>().ToList();
        if (_horizontal)
        {
            RenderHorizontal(dataRows);
            return;
        }

        var colCount = Math.Max(_headers.Count, dataRows.Count > 0 ? dataRows.Max(r => r.Count) : 0);
        if (colCount == 0)
            return;

        var widths = new int[colCount];
        for (var i = 0; i < colCount; i++)
        {
            var headerWidth = i < _headers.Count ? Helper.Width(_headers[i]) : 0;
            var maxCellWidth = dataRows.Count > 0
                ? dataRows.Max(r => i < r.Count ? Helper.Width(r[i]) : 0)
                : 0;
            widths[i] = _columnWidths.TryGetValue(i, out var explicitWidth)
                ? explicitWidth
                : Math.Max(headerWidth, maxCellWidth);
        }

        RenderBorder(widths, _headerTitle);
        if (_headers.Count > 0)
        {
            RenderRow(_headers, widths, isHeader: true);
            RenderBorder(widths);
        }

        foreach (var item in _rows)
        {
            if (item is TableSeparator)
                RenderBorder(widths);
            else if (item is IReadOnlyList<string> row)
                RenderRow(row, widths, isHeader: false);
        }

        RenderBorder(widths, _footerTitle);
    }

    private void RenderHorizontal(List<IReadOnlyList<string>> dataRows)
    {
        var transposed = new List<IReadOnlyList<string>>();
        for (var i = 0; i < _headers.Count; i++)
        {
            var row = new List<string> { _headers[i] };
            foreach (var dataRow in dataRows)
                row.Add(i < dataRow.Count ? dataRow[i] : string.Empty);
            transposed.Add(row);
        }

        var colCount = 1 + dataRows.Count;
        var widths = new int[colCount];
        for (var c = 0; c < colCount; c++)
            widths[c] = transposed.Count > 0 ? transposed.Max(r => Helper.Width(r[c])) : 0;

        RenderBorder(widths, _headerTitle);
        foreach (var row in transposed)
        {
            RenderRow(row, widths, isHeader: false, firstColHeader: true);
            RenderBorder(widths);
        }
    }

    private void RenderBorder(int[] widths, string? title = null)
    {
        var line = "+" + string.Join('+', widths.Select(w => new string('-', w + 2))) + "+";
        if (!string.IsNullOrEmpty(title) && line.Length > title.Length + 4)
        {
            var formattedTitle = $" {title} ";
            var start = (line.Length - formattedTitle.Length) / 2;
            line = line[..start] + formattedTitle + line[(start + formattedTitle.Length)..];
        }
        output.WriteLine(line);
    }

    private void RenderRow(IReadOnlyList<string> cells, int[] widths, bool isHeader, bool firstColHeader = false)
    {
        var parts = new string[widths.Length];
        for (var i = 0; i < widths.Length; i++)
        {
            var raw = i < cells.Count ? cells[i] : string.Empty;
            var visibleWidth = Helper.Width(raw);
            var pad = Math.Max(0, widths[i] - visibleWidth);
            var styled = (isHeader || (firstColHeader && i == 0)) && !string.IsNullOrEmpty(raw)
                ? $"<info>{raw}</info>"
                : raw;
            parts[i] = $" {styled}{new string(' ', pad)} ";
        }
        output.WriteLine("|" + string.Join('|', parts) + "|");
    }
}
