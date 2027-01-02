using Orchestra.Contracts.Translation;

namespace Orchestra.Component.Translation;

public enum TranslationLogLevel
{
    Warning,
    Debug
}

public sealed record TranslationLogEntry(
    TranslationLogLevel Level,
    string Message,
    string Id,
    string Domain,
    string Locale);

public class LoggingTranslator(
    ITranslator inner,
    Action<TranslationLogEntry>? logger = null) : ITranslator, ITranslatorBag, ILocaleAware
{
    private readonly ITranslator _inner = inner ?? throw new ArgumentNullException(nameof(inner));
    private readonly List<TranslationLogEntry> _logs = [];
    private readonly Lock _lock = new();

    public string Locale
    {
        get => _inner.Locale;
        set => _inner.Locale = value;
    }

    public IReadOnlyList<TranslationLogEntry> Logs
    {
        get
        {
            lock (_lock)
            {
                return _logs.ToArray();
            }
        }
    }

    public string Trans(
        string id,
        IDictionary<string, object?>? parameters = null,
        string? domain = null,
        string? locale = null)
    {
        var activeDomain = string.IsNullOrWhiteSpace(domain) ? TranslationConstants.DefaultDomain : domain;
        var activeLocale = string.IsNullOrWhiteSpace(locale) ? _inner.Locale : locale;

        var result = _inner.Trans(id, parameters, domain, locale);

        if (_inner is ITranslatorBag bag)
        {
            var catalogue = bag.GetCatalogue(activeLocale);
            if (!catalogue.Defines(id, activeDomain))
            {
                if (catalogue.Has(id, activeDomain))
                {
                    Record(new TranslationLogEntry(
                        TranslationLogLevel.Debug,
                        $"Translation use fallback catalogue for \"{id}\" in domain \"{activeDomain}\" (locale \"{activeLocale}\").",
                        id,
                        activeDomain,
                        activeLocale));
                }
                else
                {
                    Record(new TranslationLogEntry(
                        TranslationLogLevel.Warning,
                        $"Translation not found for \"{id}\" in domain \"{activeDomain}\" (locale \"{activeLocale}\").",
                        id,
                        activeDomain,
                        activeLocale));
                }
            }
        }

        return result;
    }

    public IMessageCatalogue GetCatalogue(string? locale = null)
        => _inner is ITranslatorBag bag
            ? bag.GetCatalogue(locale)
            : new MessageCatalogue(locale ?? _inner.Locale);

    public IReadOnlyList<IMessageCatalogue> GetCatalogues()
        => _inner is ITranslatorBag bag ? bag.GetCatalogues() : [];

    private void Record(TranslationLogEntry entry)
    {
        lock (_lock)
        {
            _logs.Add(entry);
        }
        logger?.Invoke(entry);
    }
}
