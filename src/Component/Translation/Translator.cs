using Orchestra.Component.Translation.Exception;
using Orchestra.Component.Translation.Formatter;
using Orchestra.Component.Translation.Loader;
using Orchestra.Contracts.Service;
using Orchestra.Contracts.Translation;

namespace Orchestra.Component.Translation;

public class Translator : ITranslator, ITranslatorBag, ILocaleAware, IResettable
{
    private readonly record struct ResourceEntry(string Format, object Resource, string Domain);

    private readonly Dictionary<string, ILoader> _loaders = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, List<ResourceEntry>> _resources = new(StringComparer.Ordinal);
    private readonly Dictionary<string, MessageCatalogue> _catalogues = new(StringComparer.Ordinal);
    private readonly Lock _lock = new();
    private readonly IMessageFormatter _formatter;
    private readonly string _defaultLocale;

    private string _locale;
    private List<string> _fallbackLocales = [];

    public string Locale
    {
        get => _locale;
        set
        {
            LocaleValidator.AssertValidLocale(value);
            _locale = value;
        }
    }

    public IReadOnlyList<string> FallbackLocales
    {
        get
        {
            lock (_lock)
            {
                return _fallbackLocales.ToArray();
            }
        }
    }

    public Translator(string locale = TranslationConstants.DefaultLocale, IMessageFormatter? formatter = null)
    {
        LocaleValidator.AssertValidLocale(locale);
        _defaultLocale = locale;
        _locale = locale;
        _formatter = formatter ?? new MessageFormatter();
    }

    public void AddLoader(string format, ILoader loader)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(format);
        ArgumentNullException.ThrowIfNull(loader);

        lock (_lock)
        {
            _loaders[format] = loader;
        }
    }

    public void AddResource(string format, object resource, string locale, string domain = TranslationConstants.DefaultDomain)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(format);
        ArgumentNullException.ThrowIfNull(resource);
        LocaleValidator.AssertValidLocale(locale);
        ArgumentException.ThrowIfNullOrWhiteSpace(domain);

        lock (_lock)
        {
            if (!_resources.TryGetValue(locale, out var list))
            {
                list = [];
                _resources[locale] = list;
            }
            list.Add(new ResourceEntry(format, resource, domain));

            // Invalidate already-loaded catalogues so newly added resources are picked up
            _catalogues.Clear();
        }
    }

    public void SetFallbackLocales(IEnumerable<string> locales)
    {
        ArgumentNullException.ThrowIfNull(locales);

        var validated = new List<string>();
        foreach (var loc in locales)
        {
            LocaleValidator.AssertValidLocale(loc);
            if (!validated.Contains(loc, StringComparer.Ordinal))
            {
                validated.Add(loc);
            }
        }

        lock (_lock)
        {
            _fallbackLocales = validated;
            _catalogues.Clear();
        }
    }

    public string Trans(
        string id,
        IDictionary<string, object?>? parameters = null,
        string? domain = null,
        string? locale = null)
    {
        ArgumentNullException.ThrowIfNull(id);

        var activeDomain = string.IsNullOrWhiteSpace(domain) ? TranslationConstants.DefaultDomain : domain;
        var activeLocale = string.IsNullOrWhiteSpace(locale) ? _locale : locale;

        if (!string.IsNullOrWhiteSpace(locale))
        {
            LocaleValidator.AssertValidLocale(locale);
        }

        var catalogue = GetCatalogue(activeLocale);

        // Symfony convention: check "{domain}+intl-icu" first if present, then "{domain}"
        var intlDomain = activeDomain.EndsWith(TranslationConstants.IntlDomainSuffix, StringComparison.Ordinal)
            ? activeDomain
            : activeDomain + TranslationConstants.IntlDomainSuffix;

        string rawMessage;
        if (catalogue.Has(id, intlDomain))
        {
            rawMessage = catalogue.Get(id, intlDomain);
        }
        else
        {
            rawMessage = catalogue.Get(id, activeDomain);
        }

        return _formatter.Format(rawMessage, activeLocale, parameters);
    }

    public IMessageCatalogue GetCatalogue(string? locale = null)
    {
        var activeLocale = string.IsNullOrWhiteSpace(locale) ? _locale : locale;
        LocaleValidator.AssertValidLocale(activeLocale);

        lock (_lock)
        {
            return GetOrLoadCatalogueLocked(activeLocale, loadingChain: []);
        }
    }

    public IReadOnlyList<IMessageCatalogue> GetCatalogues()
    {
        lock (_lock)
        {
            return _catalogues.Values.ToArray();
        }
    }

    public void Reset()
    {
        _locale = _defaultLocale;
    }

    private MessageCatalogue GetOrLoadCatalogueLocked(string locale, HashSet<string> loadingChain)
    {
        if (_catalogues.TryGetValue(locale, out var existing))
            return existing;

        var catalogue = new MessageCatalogue(locale);

        if (_resources.TryGetValue(locale, out var entries))
        {
            foreach (var entry in entries)
            {
                if (!_loaders.TryGetValue(entry.Format, out var loader))
                {
                    throw new LogicException($"No translation loader is registered for format \"{entry.Format}\".");
                }

                var loaded = loader.Load(entry.Resource, locale, entry.Domain);
                catalogue.AddCatalogue(loaded);
            }
        }

        // Cache immediately before wiring fallbacks to prevent infinite recursion
        _catalogues[locale] = catalogue;

        loadingChain.Add(locale);
        var fallbackChain = ComputeFallbackLocalesLocked(locale);
        MessageCatalogue current = catalogue;

        foreach (var fallbackLocale in fallbackChain)
        {
            if (loadingChain.Contains(fallbackLocale))
                continue;

            var fallbackCatalogue = GetOrLoadCatalogueLocked(fallbackLocale, loadingChain);
            current.AddFallbackCatalogue(fallbackCatalogue);
            current = fallbackCatalogue;
        }

        loadingChain.Remove(locale);
        return catalogue;
    }

    private List<string> ComputeFallbackLocalesLocked(string locale)
    {
        var chain = new List<string>();

        void AddCandidate(string candidate)
        {
            if (!string.Equals(candidate, locale, StringComparison.Ordinal) &&
                !chain.Contains(candidate, StringComparer.Ordinal))
            {
                chain.Add(candidate);
            }
        }

        // 1. Parent regional locale (e.g., "nl_NL" -> "nl", "en-US" -> "en")
        var sepIndex = locale.IndexOfAny(['_', '-']);
        if (sepIndex > 0)
        {
            AddCandidate(locale[..sepIndex]);
        }

        // 2. Configured fallback locales + their base languages
        foreach (var fb in _fallbackLocales)
        {
            AddCandidate(fb);
            var fbSep = fb.IndexOfAny(['_', '-']);
            if (fbSep > 0)
            {
                AddCandidate(fb[..fbSep]);
            }
        }

        return chain;
    }
}
