namespace Orchestra.Contracts.Translation;

public static class TranslatorExtensions
{
    public static string Trans(this ITranslator translator, ITranslatable translatable, string? locale = null)
    {
        ArgumentNullException.ThrowIfNull(translator);
        ArgumentNullException.ThrowIfNull(translatable);
        return translatable.Trans(translator, locale);
    }
}