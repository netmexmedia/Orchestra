using Orchestra.Contracts.Service;
using Orchestra.Contracts.Translation;

namespace Orchestra.Component.Translation;

public enum TranslationState
{
    Defined,
    Fallback,
    Missing
}

public sealed record CollectedTranslation(
    string Id,
    string Translation,
    string Domain,
    string Locale,
    TranslationState State,
    int Count,
    IReadOnlyDictionary<string, object?> Parameters);

public class DataCollectorTranslator(ITranslator inner) : ITranslator, ITranslatorBag, ILocaleAware, IResettable
{
    private readonly ITranslator _inner = inner ?? throw new ArgumentNullException(nameof(inner));
    private readonly Dictionary<string, CollectedTranslation> _messages = new(StringComparer.Ordinal);
    private readonly Lock _lock = new();

    public string Locale
    {
        get => _inner.Locale;
        set => _inner.Locale = value;
    }

    public IReadOnlyList<CollectedTranslation> CollectedMessages
    {
        get
        {
            lock (_lock)
            {
                return _messages.Values.ToArray();
            }
        }
    }

    public int CountDefines => CollectedMessages.Where(m => m.State == TranslationState.Defined).Sum(m => m.Count);
    public int CountFallbacks => CollectedMessages.Where(m => m.State == TranslationState.Fallback).Sum(m => m.Count);
    public int CountMissings => CollectedMessages.Where(m => m.State == TranslationState.Missing).Sum(m => m.Count);

    public string Trans(
        string id,
        IDictionary<string, object?>? parameters = null,
        string? domain = null,
        string? locale = null)
    {
        var activeDomain = string.IsNullOrWhiteSpace(domain) ? TranslationConstants.DefaultDomain : domain;
        var activeLocale = string.IsNullOrWhiteSpace(locale) ? _inner.Locale : locale;
        var result = _inner.Trans(id, parameters, domain, locale);

        var state = TranslationState.Defined;
        if (_inner is ITranslatorBag bag)
        {
            var catalogue = bag.GetCatalogue(activeLocale);
            if (!catalogue.Defines(id, activeDomain))
            {
                state = catalogue.Has(id, activeDomain)
                    ? TranslationState.Fallback
                    : TranslationState.Missing;
            }
        }

        var key = $"{activeLocale}:{activeDomain}:{id}";
        var paramSnapshot = parameters is null
            ? new Dictionary<string, object?>(StringComparer.Ordinal)
            : new Dictionary<string, object?>(parameters, StringComparer.Ordinal);

        lock (_lock)
        {
            if (_messages.TryGetValue(key, out var existing))
            {
                _messages[key] = existing with
                {
                    Count = existing.Count + 1,
                    Translation = result,
                    Parameters = paramSnapshot
                };
            }
            else
            {
                _messages[key] = new CollectedTranslation(
                    id,
                    result,
                    activeDomain,
                    activeLocale,
                    state,
                    1,
                    paramSnapshot);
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

    public void Reset()
    {
        lock (_lock)
        {
            _messages.Clear();
        }

        if (_inner is IResettable resettable)
        {
            resettable.Reset();
        }
    }
}
