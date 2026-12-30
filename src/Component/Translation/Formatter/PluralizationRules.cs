using System.Collections.Concurrent;

namespace Orchestra.Component.Translation.Formatter;

public static class PluralizationRules
{
    private static readonly ConcurrentDictionary<string, Func<double, int>> CustomRules = new(StringComparer.OrdinalIgnoreCase);

    public static void Set(Func<double, int> rule, string locale)
    {
        ArgumentNullException.ThrowIfNull(rule);
        LocaleValidator.AssertValidLocale(locale);
        CustomRules[locale] = rule;
    }

    public static int Get(double number, string locale)
    {
        if (string.IsNullOrWhiteSpace(locale))
            locale = TranslationConstants.DefaultLocale;

        if (CustomRules.TryGetValue(locale, out var custom))
            return custom(number);

        var sepIndex = locale.IndexOfAny(['_', '-']);
        var lang = sepIndex > 0 ? locale[..sepIndex] : locale;

        if (CustomRules.TryGetValue(lang, out custom))
            return custom(number);

        var n = Math.Abs(number);
        var i = (long)Math.Floor(n);
        var isInt = Math.Abs(n - i) < 1e-9;

        return lang.ToLowerInvariant() switch
        {
            // 1 form: Japanese, Chinese, Korean, Vietnamese, Thai, Turkish, Indonesian, Malay
            "ja" or "zh" or "ko" or "vi" or "th" or "tr" or "id" or "ms" => 0,

            // French, Portuguese (BR), Hindi: 0 and 1 share singular
            "fr" or "pt_br" or "hi" => n < 2 ? 0 : 1,

            // Germanic, Romance (es, it, pt, ca), Dutch, Nordic, Greek, etc.: exact 1 is singular
            "en" or "nl" or "de" or "da" or "sv" or "no" or "nb" or "nn" or "es" or "it" or "pt" or "ca" or "el" or "fi" or "hu" =>
                isInt && i == 1 ? 0 : 1,

            // Slavic (Russian, Ukrainian, Belarusian, Serbian, Croatian, Bosnian): 3 forms (one, few, many)
            "ru" or "uk" or "be" or "sr" or "hr" or "bs" =>
                !isInt ? 2 :
                (i % 10 == 1 && i % 100 != 11) ? 0 :
                (i % 10 >= 2 && i % 10 <= 4 && (i % 100 < 10 || i % 100 >= 20)) ? 1 : 2,

            // Polish: 3 forms
            "pl" =>
                !isInt ? 2 :
                i == 1 ? 0 :
                (i % 10 >= 2 && i % 10 <= 4 && (i % 100 < 12 || i % 100 > 14)) ? 1 : 2,

            // Czech, Slovak: 3 forms
            "cs" or "sk" =>
                !isInt ? 2 :
                i == 1 ? 0 :
                (i >= 2 && i <= 4) ? 1 : 2,

            // Arabic: 6 forms (zero, one, two, few, many, other)
            "ar" =>
                !isInt ? 5 :
                i == 0 ? 0 :
                i == 1 ? 1 :
                i == 2 ? 2 :
                (i % 100 >= 3 && i % 100 <= 10) ? 3 :
                (i % 100 >= 11 && i % 100 <= 99) ? 4 : 5,

            _ => isInt && i == 1 ? 0 : 1
        };
    }

    public static string GetCldrCategory(double number, string locale)
    {
        var sepIndex = locale.IndexOfAny(['_', '-']);
        var lang = (sepIndex > 0 ? locale[..sepIndex] : locale).ToLowerInvariant();
        var index = Get(number, locale);

        return lang switch
        {
            "ja" or "zh" or "ko" or "vi" or "th" or "tr" or "id" or "ms" => "other",
            "ru" or "uk" or "be" or "sr" or "hr" or "bs" or "pl" or "cs" or "sk" => index switch
            {
                0 => "one",
                1 => "few",
                _ => "many"
            },
            "ar" => index switch
            {
                0 => "zero",
                1 => "one",
                2 => "two",
                3 => "few",
                4 => "many",
                _ => "other"
            },
            _ => index == 0 ? "one" : "other"
        };
    }
}
