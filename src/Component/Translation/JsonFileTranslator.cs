using System.Collections.Concurrent;
using System.Text.Json;
using Orchestra.Component.Translation.Exception;
using Orchestra.Contracts.Translation;

namespace Orchestra.Component.Translation;

public class JsonFileTranslator(
    string translationsDirectory,
    string defaultLocale = TranslationConstants.DefaultLocale) : ITranslator
{
    private readonly ConcurrentDictionary<string, Dictionary<string, string>> _catalogs = new(StringComparer.OrdinalIgnoreCase);
    private readonly string _defaultLocale = defaultLocale;

    public string Locale { get; set; } = defaultLocale;

    public void ClearCache() => _catalogs.Clear();

    public string Trans(string id, IDictionary<string, object?>? parameters = null, string? domain = null, string? locale = null)
    {
        var activeDomain = string.IsNullOrWhiteSpace(domain) ? TranslationConstants.DefaultDomain : domain;
        var activeLocale = string.IsNullOrWhiteSpace(locale) ? Locale : locale;

        var message = LookupWithFallback(activeDomain, activeLocale, id) ?? id;

        if (parameters is not null)
        {
            foreach (var (key, value) in parameters)
            {
                var token = key.Length > 2 &&
                            key.StartsWith(TranslationConstants.ParameterWrapper) &&
                            key.EndsWith(TranslationConstants.ParameterWrapper)
                    ? key
                    : $"{TranslationConstants.ParameterWrapper}{key}{TranslationConstants.ParameterWrapper}";

                message = message.Replace(token, value?.ToString() ?? string.Empty, StringComparison.Ordinal);
            }
        }

        return message;
    }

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
        var cacheKey = $"{domain}.{locale}";
        var catalog = _catalogs.GetOrAdd(cacheKey, _ => LoadCatalog(domain, locale));
        return catalog.GetValueOrDefault(id);
    }

    private Dictionary<string, string> LoadCatalog(string domain, string locale)
    {
        var filePath = Path.Combine(translationsDirectory, string.Format(TranslationConstants.CatalogFilePattern, domain, locale));
        if (!File.Exists(filePath))
            return new Dictionary<string, string>(StringComparer.Ordinal);

        try
        {
            var json = File.ReadAllText(filePath);
            using var doc = JsonDocument.Parse(json);
            var catalog = new Dictionary<string, string>(StringComparer.Ordinal);
            FlattenElement(doc.RootElement, prefix: null, catalog);
            return catalog;
        }
        catch (JsonException ex)
        {
            throw new InvalidResourceException(filePath, $"Invalid JSON translation catalog \"{filePath}\": {ex.Message}", ex);
        }
    }

    private static void FlattenElement(JsonElement element, string? prefix, Dictionary<string, string> target)
    {
        if (element.ValueKind != JsonValueKind.Object)
            return;

        foreach (var prop in element.EnumerateObject())
        {
            var fullKey = string.IsNullOrEmpty(prefix) ? prop.Name : $"{prefix}.{prop.Name}";
            if (prop.Value.ValueKind == JsonValueKind.Object)
            {
                FlattenElement(prop.Value, fullKey, target);
            }
            else if (prop.Value.ValueKind == JsonValueKind.String)
            {
                target[fullKey] = prop.Value.GetString() ?? string.Empty;
            }
            else
            {
                target[fullKey] = prop.Value.ToString();
            }
        }
    }
}
