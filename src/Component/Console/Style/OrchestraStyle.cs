using Orchestra.Component.Console.Helper;
using Orchestra.Component.Console.Output;
using Orchestra.Contracts.Console;

namespace Orchestra.Component.Console.Style;

public class OrchestraStyle : ConsoleOutput, IStyle
{
    private readonly IInput _input;
    private readonly IOutput _output;
    private readonly QuestionHelper _questionHelper = new();
    private ProgressBar? _progressBar;

    public IInput Input => _input;
    public IOutput Output => _output;

    public OrchestraStyle(IInput input, IOutput output)
        : base(output.Verbosity, output.IsDecorated, output.Formatter)
    {
        _input = input;
        _output = output;
        ErrorOutput = output is ConsoleOutput co ? co.ErrorOutput : output;
    }

    protected override void DoWrite(string message, bool newLine)
        => _output.Write(message, newLine, Verbosity);

    public override void Write(string message, bool newLine = false, OutputVerbosity verbosity = OutputVerbosity.Normal)
        => _output.Write(message, newLine, verbosity);

    public override void WriteLine(string message = "")
    {
        if (_output is ConsoleOutput co)
            co.WriteLine(message);
        else
            _output.Write(message, newLine: true, OutputVerbosity.Normal);
    }

    public override void WriteLine(string message = "", OutputVerbosity verbosity = OutputVerbosity.Normal)
    {
        if (Verbosity < verbosity)
            return;

        if (verbosity == OutputVerbosity.Normal)
            WriteLine(message);
        else
            _output.Write(message, newLine: true, verbosity);
    }

    public override void Success(string message)
    {
        if (_output is ConsoleOutput co)
            co.Success(message);
        else
            Block(message, "OK", "fg=black;bg=green", " ", padding: true);
    }

    public override void Error(string message)
    {
        if (_output is ConsoleOutput co)
            co.Error(message);
        else
            Block(message, "ERROR", "fg=white;bg=red", " ", padding: true);
    }

    public void Title(string message)
    {
        WriteLine();
        WriteLine($"<comment>{message}</comment>");
        WriteLine($"<comment>{new string('=', Helper.Helper.Width(message))}</comment>");
    }

    public void Section(string message)
    {
        WriteLine();
        WriteLine($"<comment>{message}</comment>");
        WriteLine($"<comment>{new string('-', Helper.Helper.Width(message))}</comment>");
    }

    public void Listing(IEnumerable<string> elements)
    {
        foreach (var element in elements)
            WriteLine($" * {element}");
        WriteLine();
    }

    public void Text(string message) => WriteLine($" {message}");

    public void Text(IEnumerable<string> messages)
    {
        foreach (var message in messages)
            Text(message);
    }

    public void Comment(string message) => WriteLine($" // {message}");

    public void Warning(string message) => Block(message, "WARNING", "fg=black;bg=yellow", " ", padding: true);

    public void Note(string message) => WriteLine($"{ConsoleConstants.NotePrefix}{message}");

    public void Caution(string message) => Block(message, "CAUTION", "fg=white;bg=red", " ! ", padding: true);

    public void Block(string message, string? type = null, string? style = null, string prefix = " ", bool padding = false)
    {
        var lines = message.Split(["\r\n", "\n"], StringSplitOptions.None);
        var header = type is not null ? $"[{type}] " : string.Empty;
        var maxLen = lines.Select((l, idx) => Helper.Helper.Width(prefix + (idx == 0 ? header : new string(' ', header.Length)) + l)).Max() + 1;
        var width = Math.Max(maxLen, 40);

        if (padding)
            WriteBlockLine(new string(' ', width), style);

        for (var i = 0; i < lines.Length; i++)
        {
            var linePrefix = prefix + (i == 0 ? header : new string(' ', header.Length));
            var content = linePrefix + lines[i];
            var pad = Math.Max(0, width - Helper.Helper.Width(content));
            WriteBlockLine(content + new string(' ', pad), style);
        }

        if (padding)
            WriteBlockLine(new string(' ', width), style);

        WriteLine();
    }

    private void WriteBlockLine(string text, string? style)
    {
        if (string.IsNullOrEmpty(style))
            WriteLine(text);
        else
            WriteLine($"<{style}>{text}</>");
    }

    public void Table(IReadOnlyList<string> headers, IEnumerable<IReadOnlyList<string>> rows)
    {
        var rowList = rows.ToList();
        var colCount = Math.Max(headers.Count, rowList.Count > 0 ? rowList.Max(r => r.Count) : 0);
        if (colCount == 0)
            return;

        var widths = new int[colCount];
        for (var i = 0; i < colCount; i++)
        {
            var headerWidth = i < headers.Count ? Helper.Helper.Width(headers[i]) : 0;
            var maxCellWidth = rowList.Count > 0 ? rowList.Max(r => i < r.Count ? Helper.Helper.Width(r[i]) : 0) : 0;
            widths[i] = Math.Max(headerWidth, maxCellWidth) + 2;
        }

        WriteLine(string.Concat(Enumerable.Range(0, colCount).Select(i => (i < headers.Count ? headers[i] : string.Empty).PadRight(widths[i]))));
        WriteLine(new string('-', widths.Sum()));
        foreach (var row in rowList)
            WriteLine(string.Concat(Enumerable.Range(0, colCount).Select(i => (i < row.Count ? row[i] : string.Empty).PadRight(widths[i]))));
    }

    public void HorizontalTable(IReadOnlyList<string> headers, IEnumerable<IReadOnlyList<string>> rows)
        => new Table(_output).SetHorizontal().SetHeaders(headers).SetRows(rows).Render();

    public void DefinitionList(IEnumerable<KeyValuePair<string, string>> definitions)
    {
        var items = definitions.ToList();
        if (items.Count == 0)
            return;

        var keyWidth = items.Max(kv => Helper.Helper.Width(kv.Key)) + 2;
        foreach (var (key, value) in items)
            WriteLine($" <info>{key.PadRight(keyWidth)}</info> {value}");
        WriteLine();
    }

    public string? Ask(string question, string? defaultValue = null, Func<string?, string?>? validator = null)
    {
        var q = new Question(question, defaultValue);
        if (validator is not null)
            q.Validator = v => validator(v?.ToString());

        return _questionHelper.Ask(_input, _output, q)?.ToString();
    }

    public string? AskHidden(string question, Func<string?, string?>? validator = null)
    {
        var q = new Question(question) { IsHidden = true };
        if (validator is not null)
            q.Validator = v => validator(v?.ToString());

        return _questionHelper.Ask(_input, _output, q)?.ToString();
    }

    public bool Confirm(string question, bool defaultValue = true)
    {
        var q = new ConfirmationQuestion(question, defaultValue);
        return _questionHelper.Ask(_input, _output, q) is true;
    }

    public string Choice(string question, IReadOnlyList<string> choices, string? defaultValue = null)
    {
        var q = new ChoiceQuestion(question, choices, defaultValue);
        return _questionHelper.Ask(_input, _output, q)?.ToString() ?? defaultValue ?? choices[0];
    }

    public void NewLine(int count = 1)
    {
        for (var i = 0; i < count; i++)
            WriteLine();
    }

    public void ProgressStart(int max = 0)
    {
        _progressBar = new ProgressBar(_output, max);
        _progressBar.Start();
    }

    public void ProgressAdvance(int step = 1)
    {
        _progressBar ??= new ProgressBar(_output);
        _progressBar.Advance(step);
    }

    public void ProgressFinish()
    {
        _progressBar?.Finish();
        _progressBar = null;
    }
}
