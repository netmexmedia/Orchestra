using Orchestra.Component.Console.Input;
using Orchestra.Component.Console.Output;

namespace Orchestra.Component.Console.Style;

public class OrchestraStyle(ConsoleInput input, ConsoleOutput output) : ConsoleOutput
{
    public ConsoleInput Input { get; } = input;

    public override void WriteLine(string message = "") => output.WriteLine(message);
    public override void Success(string message) => output.Success(message);
    public override void Error(string message) => output.Error(message);

    public void Title(string message)
    {
        System.Console.ForegroundColor = ConsoleColor.Cyan;
        WriteLine();
        WriteLine(message);
        WriteLine(new string('=', message.Length));
        System.Console.ResetColor();
    }

    public void Section(string message)
    {
        System.Console.ForegroundColor = ConsoleColor.Yellow;
        WriteLine();
        WriteLine(message);
        WriteLine(new string('-', message.Length));
        System.Console.ResetColor();
    }

    public void Note(string message)
    {
        System.Console.ForegroundColor = ConsoleColor.DarkYellow;
        WriteLine($"{ConsoleConstants.NotePrefix}{message}");
        System.Console.ResetColor();
    }

    public void Table(IReadOnlyList<string> headers, IEnumerable<IReadOnlyList<string>> rows)
    {
        var rowList = rows.ToList();
        var widths = new int[headers.Count];
        for (var i = 0; i < headers.Count; i++)
            widths[i] = Math.Max(headers[i].Length, rowList.Count > 0 ? rowList.Max(r => i < r.Count ? r[i].Length : 0) : 0) + 2;

        WriteLine(string.Concat(headers.Select((h, i) => h.PadRight(widths[i]))));
        WriteLine(new string('-', widths.Sum()));
        foreach (var row in rowList)
            WriteLine(string.Concat(row.Select((cell, i) => cell.PadRight(widths[i]))));
    }
}