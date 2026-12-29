using System.Text;
using System.Text.RegularExpressions;
using Orchestra.Component.Console.Exception;
using Orchestra.Contracts.Console;

namespace Orchestra.Component.Console.Formatter;

public partial class OutputFormatter : IOutputFormatter
{
    private readonly Dictionary<string, IOutputFormatterStyle> _styles = new(StringComparer.OrdinalIgnoreCase);

    public bool IsDecorated { get; set; }

    public OutputFormatter(bool decorated = false, IDictionary<string, IOutputFormatterStyle>? styles = null)
    {
        IsDecorated = decorated;

        SetStyle("error", new OutputFormatterStyle("white", "red"));
        SetStyle("info", new OutputFormatterStyle("green"));
        SetStyle("comment", new OutputFormatterStyle("yellow"));
        SetStyle("question", new OutputFormatterStyle("black", "cyan"));

        if (styles is not null)
        {
            foreach (var (name, style) in styles)
                SetStyle(name, style);
        }
    }

    public static string Escape(string text)
    {
        var escaped = Regex.Replace(text, @"([^\\]?)<", "$1\\<");
        return EscapeTrailingBackslash(escaped);
    }

    public static string EscapeTrailingBackslash(string text)
    {
        if (text.EndsWith('\\'))
        {
            var trimmed = text.TrimEnd('\\');
            var count = text.Length - trimmed.Length;
            text = trimmed + new string('\\', count * 2);
        }
        return text;
    }

    public void SetStyle(string name, IOutputFormatterStyle style) => _styles[name] = style;

    public bool HasStyle(string name) => _styles.ContainsKey(name);

    public IOutputFormatterStyle GetStyle(string name)
    {
        if (!_styles.TryGetValue(name, out var style))
            throw new InvalidArgumentException($"Undefined style: \"{name}\".");

        return style;
    }

    public string Format(string? message)
    {
        if (string.IsNullOrEmpty(message))
            return string.Empty;

        var offset = 0;
        var output = new StringBuilder();
        var styleStack = new Stack<IOutputFormatterStyle>();

        foreach (Match match in TagRegex().Matches(message))
        {
            var pos = match.Index;
            var text = match.Value;

            if (pos > 0 && message[pos - 1] == '\\')
                continue;

            output.Append(ApplyCurrentStyle(message[offset..pos], styleStack));
            offset = pos + text.Length;

            var open = text[1] != '/';
            var tag = open ? text[1..^1] : text[2..^1];

            if (!open && string.IsNullOrEmpty(tag))
            {
                if (styleStack.Count > 0)
                    styleStack.Pop();
            }
            else
            {
                var style = CreateStyleFromString(tag);
                if (style is null)
                {
                    output.Append(ApplyCurrentStyle(text, styleStack));
                }
                else if (open)
                {
                    styleStack.Push(style);
                }
                else if (styleStack.Count > 0)
                {
                    styleStack.Pop();
                }
            }
        }

        output.Append(ApplyCurrentStyle(message[offset..], styleStack));
        return output.ToString().Replace("\\<", "<").Replace("\\\\", "\\");
    }

    private string ApplyCurrentStyle(string text, Stack<IOutputFormatterStyle> styleStack)
    {
        if (string.IsNullOrEmpty(text) || !IsDecorated || styleStack.Count == 0)
            return text;

        var result = text;
        foreach (var style in styleStack)
            result = style.Apply(result);

        return result;
    }

    private IOutputFormatterStyle? CreateStyleFromString(string tag)
    {
        if (_styles.TryGetValue(tag, out var existing))
            return existing;

        var matches = InlineStyleRegex().Matches(tag);
        if (matches.Count == 0)
            return null;

        var style = new OutputFormatterStyle();
        foreach (Match match in matches)
        {
            var type = match.Groups[1].Value.ToLowerInvariant();
            var values = match.Groups[2].Value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            switch (type)
            {
                case "fg":
                    style.SetForeground(values.FirstOrDefault());
                    break;
                case "bg":
                    style.SetBackground(values.FirstOrDefault());
                    break;
                case "options":
                    foreach (var opt in values)
                        style.SetOption(opt);
                    break;
                default:
                    return null;
            }
        }

        return style;
    }

    [GeneratedRegex(@"<[a-z][a-z0-9,_=;-]*>|</([a-z][a-z0-9,_=;-]*)?>", RegexOptions.IgnoreCase, 1000)]
    private static partial Regex TagRegex();

    [GeneratedRegex(@"([^=;]+)=([^=;]+)", RegexOptions.IgnoreCase, 1000)]
    private static partial Regex InlineStyleRegex();
}
