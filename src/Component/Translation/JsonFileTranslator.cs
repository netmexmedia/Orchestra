using System.Collections.Concurrent;
using Orchestra.Component.Translation.Formatter;
using Orchestra.Component.Translation.Loader;
using Orchestra.Contracts.Service;
using Orchestra.Contracts.Translation;

namespace Orchestra.Component.Translation;

public class JsonFileTranslator : ITranslator, ITranslatorBag, ILocaleAware, IResettable
{
    private readonly ConcurrentDictionary<string, Lazy<IMessageCatalogue>> _catalogs = new(StringComparer.OrdinalIgnoreCase);
    private readonly JsonFileLoader _loader = new();
    private readonly IMessageFormatter _formatter;
    private readonly string _translationsDirectory;
    private readonly string _defaultLocale;
    private string _locale;

    public string Locale
    {
        get => _locale;
        set
        {
            LocaleValidator.AssertValidLocale(value);
            _locale = value;
        }
    }

    public JsonFileTranslator(
        string translationsDirectory,
        string defaultLocale = TranslationConstants.DefaultLocale,
        IMessageFormatter? formatter = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(translationsDirectory);
        LocaleValidator.AssertValidLocale(defaultLocale);

        _translationsDirectory = translationsDirectory;
        _defaultLocale = defaultLocale;
        _locale = defaultLocale;
        _formatter = formatter ?? new MessageFormatter();
    }

    public void ClearCache() => _catalogs.Clear();

    public void Reset() => _locale = _defaultLocale;

    public string Trans(
        string id,
        IDictionary<string, object?>? parameters = null,
        string? domain = null,
        string? locale = null)
    {
        ArgumentNullException.ThrowIfNull(id);

        var activeDomain = string.IsNullOrWhiteSpace(domain) ? TranslationConstants.DefaultDomain : domain;
        LocaleValidator.AssertSafeDomain(activeDomain);

        var activeLocale = string.IsNullOrWhiteSpace(locale) ? _locale : locale;
        LocaleValidator.AssertValidLocale(activeLocale);

        var message = LookupWithFallback(activeDomain, activeLocale, id) ?? id;
        return _formatter.Format(message, activeLocale, parameters);
    }

    public IMessageCatalogue GetCatalogue(string? locale = null)
    {
        var activeLocale = string.IsNullOrWhiteSpace(locale) ? _locale : locale;
        LocaleValidator.AssertValidLocale(activeLocale);
        return GetOrLoadDomainCatalogue(TranslationConstants.DefaultDomain, activeLocale);
    }

    public IReadOnlyList<IMessageCatalogue> GetCatalogues()
        => _catalogs.Values.Where(l => l.IsValueCreated).Select(l => l.Value).ToArray();

    private string? LookupWithFallback(string domain, string locale, string id)
    {
        var direct = Lookup(domain, locale, id);
        if (direct is not null)
            return direct;

        var sepIndex = locale.IndexOfAny(['_', '-']);
        if (sepIndex > 0)
        {
            var baseLang = locale[..sepIndex];
            var langMatch = Lookup(domain, baseLang, id);
            if (langMatch is not null)
                return langMatch;
        }

        if (!locale.Equals(_defaultLocale, StringComparison.OrdinalIgnoreCase))
            return Lookup(domain, _defaultLocale, id);

        return null;
    }

    private string? Lookup(string domain, string locale, string id)
    {
        var catalogue = GetOrLoadDomainCatalogue(domain, locale);
        return catalogue.Defines(id, domain) ? catalogue.Get(id, domain) : null;
    }

    private IMessageCatalogue GetOrLoadDomainCatalogue(string domain, string locale)
    {
        var cacheKey = $"{domain}.{locale}";
        var lazy = _catalogs.GetOrAdd(
            cacheKey,
            _ => new Lazy<IMessageCatalogue>(
                () => LoadCatalog(domain, locale),
                LazyThreadSafetyMode.ExecutionAndPublication));

        try
        {
            return lazy.Value;
        }
        catch
        {
            // Evict faulted Lazy<T> so transient I/O errors are not permanently cached
            _catalogs.TryRemove(KeyValuePair.Create(cacheKey, lazy));
            throw;
        }
    }

    private IMessageCatalogue LoadCatalog(string domain, string locale)
    {
        var fileName = string.Format(TranslationConstants.CatalogFilePattern, domain, locale);
        var filePath = Path.Combine(_translationsDirectory, fileName);

        // Ensure resolved path remains strictly inside _translationsDirectory
        var fullRoot = Path.GetFullPath(_translationsDirectory);
        var fullTarget = Path.GetFullPath(filePath);
        if (!fullTarget.StartsWith(fullRoot, StringComparison.OrdinalIgnoreCase))
        {
            throw new Exception.InvalidArgumentException($"Translation path \"{filePath}\" escapes the configured translations directory.");
        }

        if (!File.Exists(filePath))
            return new MessageCatalogue(locale);

        return _loader.Load(filePath, locale, domain);
    }
}
