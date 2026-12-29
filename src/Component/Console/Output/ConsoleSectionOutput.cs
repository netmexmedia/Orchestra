using Orchestra.Contracts.Console;

namespace Orchestra.Component.Console.Output;

public class ConsoleSectionOutput : StreamOutput
{
    private readonly List<string> _content = [];
    private int _lines;

    public IReadOnlyList<string> Content => _content;

    public ConsoleSectionOutput(
        TextWriter stream,
        List<ConsoleSectionOutput> sections,
        OutputVerbosity verbosity = OutputVerbosity.Normal,
        bool decorated = false,
        IOutputFormatter? formatter = null)
        : base(stream, verbosity, decorated, formatter)
    {
        sections.Insert(0, this);
    }

    public void Clear(int? lines = null)
    {
        if (_content.Count == 0 || !IsDecorated)
            return;

        if (lines is { } count)
        {
            var toRemove = Math.Min(count, _content.Count);
            _content.RemoveRange(_content.Count - toRemove, toRemove);
            base.DoWrite($"\x1b[{toRemove}A\x1b[0J", newLine: false);
            _lines = Math.Max(0, _lines - toRemove);
        }
        else
        {
            if (_lines > 0)
                base.DoWrite($"\x1b[{_lines}A\x1b[0J", newLine: false);
            _content.Clear();
            _lines = 0;
        }
    }

    public void Overwrite(string message)
    {
        Clear();
        WriteLine(message);
    }

    protected override void DoWrite(string message, bool newLine)
    {
        var text = newLine ? message + Environment.NewLine : message;
        var splitLines = text.Split(["\r\n", "\n"], StringSplitOptions.None);
        foreach (var line in splitLines)
        {
            if (line.Length > 0)
                _content.Add(line);
        }

        _lines += message.Split(["\r\n", "\n"], StringSplitOptions.None).Length + (newLine ? 1 : 0);
        base.DoWrite(message, newLine);
    }
}