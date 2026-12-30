using Orchestra.Component.Translation.Formatter;
using Orchestra.Contracts.Translation;

namespace Orchestra.Component.Translation;

public class IdentityTranslator(
    IMessageFormatter? formatter = null,
    string locale = TranslationConstants.DefaultLocale) : ITranslator, ILocaleAware
{
    private readonly IMessageFormatter _formatter = formatter ?? new MessageFormatter();
    private string _locale = locale;

    public string Locale
    {
        get => _locale;
        set
        {
            LocaleValidator.AssertValidLocale(value);
            _locale = value;
        }
    }

    public string Trans(
        string id,
        IDictionary<string, object?>? parameters = null,
        string? domain = null,
        string? locale = null)
    {
        ArgumentNullException.ThrowIfNull(id);
        var activeLocale = string.IsNullOrWhiteSpace(locale) ? _locale : locale;
        return _formatter.Format(id, activeLocale, parameters);
    }
}