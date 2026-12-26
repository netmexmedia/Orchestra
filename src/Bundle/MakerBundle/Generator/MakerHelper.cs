using Orchestra.Component.Console.Input;

namespace Orchestra.Bundle.MakerBundle.Generator;

internal static class MakerHelper
{
    public static string Ask(ConsoleInput input, int argIndex, string question, string defaultValue = "")
    {
        var existing = input.GetArgument(argIndex);
        if (!string.IsNullOrWhiteSpace(existing))
            return existing.Trim();

        System.Console.Write(string.IsNullOrEmpty(defaultValue)
            ? $" {question}: "
            : $" {question} [{defaultValue}]: ");

        var answer = System.Console.ReadLine()?.Trim();
        return string.IsNullOrEmpty(answer) ? defaultValue : answer;
    }

    public static string ToPascalCase(string raw)
    {
        var cleaned = raw.Replace("Controller", "", StringComparison.OrdinalIgnoreCase)
            .Replace("Command", "", StringComparison.OrdinalIgnoreCase);

        var parts = cleaned.Split(['-', '_', ':', ' ', '/'], StringSplitOptions.RemoveEmptyEntries);
        return string.Concat(parts.Select(p => char.ToUpperInvariant(p[0]) + p[1..]));
    }

    public static string ToKebabCase(string pascal)
    {
        if (string.IsNullOrEmpty(pascal)) return string.Empty;
        var chars = new List<char>();
        for (var i = 0; i < pascal.Length; i++)
        {
            if (i > 0 && char.IsUpper(pascal[i]))
                chars.Add('-');
            chars.Add(char.ToLowerInvariant(pascal[i]));
        }
        return new string(chars.ToArray());
    }

    public static string ToSnakeCase(string name)
        => ToKebabCase(name).Replace('-', '_');

    public static string Pluralize(string word)
    {
        if (string.IsNullOrEmpty(word)) return word;
        if (word.EndsWith('y') && word.Length > 1 && !"aeiou".Contains(char.ToLowerInvariant(word[^2])))
            return word[..^1] + "ies";
        if (word.EndsWith('s') || word.EndsWith("ch") || word.EndsWith("sh") || word.EndsWith('x'))
            return word + "es";
        return word + "s";
    }
}