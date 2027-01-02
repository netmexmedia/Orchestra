using System.Text.RegularExpressions;
using Orchestra.Contracts.Console;

namespace Orchestra.Component.Console.Helper;

public abstract partial class Helper : IHelper
{
    public abstract string Name { get; }
    public HelperSet? HelperSet { get; set; }

    public static int Width(string? str)
    {
        if (string.IsNullOrEmpty(str))
            return 0;

        return RemoveDecoration(null, str).Length;
    }

    public static string RemoveDecoration(IOutputFormatter? formatter, string text)
    {
        var stripped = AnsiEscapeRegex().Replace(text, string.Empty);
        if (formatter is not null)
        {
            var wasDecorated = formatter.IsDecorated;
            formatter.IsDecorated = false;
            stripped = formatter.Format(stripped);
            formatter.IsDecorated = wasDecorated;
        }
        return stripped;
    }

    [GeneratedRegex(@"\x1b\[[^m]*m")]
    private static partial Regex AnsiEscapeRegex();
}