using System.Text.RegularExpressions;
using Orchestra.Component.Translation.Exception;

namespace Orchestra.Component.Translation;

internal static partial class LocaleValidator
{
    [GeneratedRegex(@"^[a-zA-Z0-9_@=\-]+$", RegexOptions.CultureInvariant)]
    private static partial Regex ValidLocaleRegex();

    public static void AssertValidLocale(string? locale)
    {
        if (string.IsNullOrWhiteSpace(locale) || !ValidLocaleRegex().IsMatch(locale))
        {
            throw new InvalidArgumentException($"Invalid \"{locale}\" locale.");
        }
    }

    public static void AssertSafeDomain(string domain)
    {
        if (string.IsNullOrWhiteSpace(domain)
            || domain.Contains('/')
            || domain.Contains('\\')
            || domain.Contains("..", StringComparison.Ordinal))
        {
            throw new InvalidArgumentException($"Invalid translation domain \"{domain}\".");
        }
    }
}