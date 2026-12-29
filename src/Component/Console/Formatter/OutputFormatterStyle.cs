using Orchestra.Component.Console.Exception;
using Orchestra.Contracts.Console;

namespace Orchestra.Component.Console.Formatter;

public class OutputFormatterStyle : IOutputFormatterStyle
{
    private static readonly Dictionary<string, (int Set, int Unset)> ForegroundColors = new(StringComparer.OrdinalIgnoreCase)
    {
        ["black"] = (30, 39),
        ["red"] = (31, 39),
        ["green"] = (32, 39),
        ["yellow"] = (33, 39),
        ["blue"] = (34, 39),
        ["magenta"] = (35, 39),
        ["cyan"] = (36, 39),
        ["white"] = (37, 39),
        ["default"] = (39, 39),
        ["gray"] = (90, 39),
        ["bright-red"] = (91, 39),
        ["bright-green"] = (92, 39),
        ["bright-yellow"] = (93, 39),
        ["bright-blue"] = (94, 39),
        ["bright-magenta"] = (95, 39),
        ["bright-cyan"] = (96, 39),
        ["bright-white"] = (97, 39),
    };

    private static readonly Dictionary<string, (int Set, int Unset)> BackgroundColors = new(StringComparer.OrdinalIgnoreCase)
    {
        ["black"] = (40, 49),
        ["red"] = (41, 49),
        ["green"] = (42, 49),
        ["yellow"] = (43, 49),
        ["blue"] = (44, 49),
        ["magenta"] = (45, 49),
        ["cyan"] = (46, 49),
        ["white"] = (47, 49),
        ["default"] = (49, 49),
        ["gray"] = (100, 49),
        ["bright-red"] = (101, 49),
        ["bright-green"] = (102, 49),
        ["bright-yellow"] = (103, 49),
        ["bright-blue"] = (104, 49),
        ["bright-magenta"] = (105, 49),
        ["bright-cyan"] = (106, 49),
        ["bright-white"] = (107, 49),
    };

    private static readonly Dictionary<string, (int Set, int Unset)> AvailableOptions = new(StringComparer.OrdinalIgnoreCase)
    {
        ["bold"] = (1, 22),
        ["underscore"] = (4, 24),
        ["blink"] = (5, 25),
        ["reverse"] = (7, 27),
        ["conceal"] = (8, 28),
    };

    private (int Set, int Unset)? _foreground;
    private (int Set, int Unset)? _background;
    private readonly List<(int Set, int Unset)> _options = [];

    public OutputFormatterStyle(string? foreground = null, string? background = null, IEnumerable<string>? options = null)
    {
        if (foreground is not null)
            SetForeground(foreground);
        if (background is not null)
            SetBackground(background);
        if (options is not null)
            SetOptions(options);
    }

    public void SetForeground(string? color)
    {
        if (string.IsNullOrEmpty(color))
        {
            _foreground = null;
            return;
        }

        if (!ForegroundColors.TryGetValue(color, out var code))
            throw new InvalidArgumentException($"Invalid foreground color specified: \"{color}\". Expected one of ({string.Join(", ", ForegroundColors.Keys)}).");

        _foreground = code;
    }

    public void SetBackground(string? color)
    {
        if (string.IsNullOrEmpty(color))
        {
            _background = null;
            return;
        }

        if (!BackgroundColors.TryGetValue(color, out var code))
            throw new InvalidArgumentException($"Invalid background color specified: \"{color}\". Expected one of ({string.Join(", ", BackgroundColors.Keys)}).");

        _background = code;
    }

    public void SetOption(string option)
    {
        if (!AvailableOptions.TryGetValue(option, out var code))
            throw new InvalidArgumentException($"Invalid option specified: \"{option}\". Expected one of ({string.Join(", ", AvailableOptions.Keys)}).");

        if (!_options.Contains(code))
            _options.Add(code);
    }

    public void UnsetOption(string option)
    {
        if (!AvailableOptions.TryGetValue(option, out var code))
            throw new InvalidArgumentException($"Invalid option specified: \"{option}\". Expected one of ({string.Join(", ", AvailableOptions.Keys)}).");

        _options.Remove(code);
    }

    public void SetOptions(IEnumerable<string> options)
    {
        _options.Clear();
        foreach (var option in options)
            SetOption(option);
    }

    public string Apply(string text)
    {
        var setCodes = new List<int>();
        var unsetCodes = new List<int>();

        if (_foreground is { } fg)
        {
            setCodes.Add(fg.Set);
            unsetCodes.Add(fg.Unset);
        }

        if (_background is { } bg)
        {
            setCodes.Add(bg.Set);
            unsetCodes.Add(bg.Unset);
        }

        foreach (var opt in _options)
        {
            setCodes.Add(opt.Set);
            unsetCodes.Add(opt.Unset);
        }

        if (setCodes.Count == 0)
            return text;

        return $"\x1b[{string.Join(';', setCodes)}m{text}\x1b[{string.Join(';', unsetCodes)}m";
    }
}
