using System.Collections.Concurrent;
using System.Text.Json;
using Orchestra.Contracts.Translation;

namespace Orchestra.Component.Translation;

public class JsonFileTranslator(string translationsDirectory, string defaultLocale = "en") : ITranslator
{
    private readonly ConcurrentDictionary<string, Dictionary<string, string>> _catalogs = new(StringComparer.OrdinalIgnoreCase);
    private readonly string _defaultLocale = defaultLocale;

    public string Locale { get; set; } = defaultLocale;

    public string Trans(string id, IDictionary<string, object?>? parameters = null, string? domain = null, string? locale = null)
    {
        var activeDomain = string.IsNullOrWhiteSpace(domain) ? "messages" : domain;
        var activeLocale = string.IsNullOrWhiteSpace(locale) ? Locale : locale;

        var message = Lookup(activeDomain, activeLocale, id)
                      ?? (!activeLocale.Equals(_defaultLocale, StringComparison.OrdinalIgnoreCase)
                          ? Lookup(activeDomain, _defaultLocale, id)
                          : null)
                      ?? id;

        if (parameters is not null)
        {
            foreach (var (key, value) in parameters)
            {
                var token = key.StartsWith('%') && key.EndsWith('%') ? key : $"%{key}%";
                message = message.Replace(token, value?.ToString() ?? string.Empty, StringComparison.Ordinal);
            }
        }

        return message;
    }

    private string? Lookup(string domain, string locale, string id)
    {
        var cacheKey = $"{domain}.{locale}";
        var catalog = _catalogs.GetOrAdd(cacheKey, _ => LoadCatalog(domain, locale));
        return catalog.GetValueOrDefault(id);
    }

    private Dictionary<string, string> LoadCatalog(string domain, string locale)
    {
        var filePath = Path.Combine(translationsDirectory, $"{domain}.{locale}.json");
        if (!File.Exists(filePath))
            return new Dictionary<string, string>(StringComparer.Ordinal);

        var json = File.ReadAllText(filePath);
        return JsonSerializer.Deserialize<Dictionary<string, string>>(json)
               ?? new Dictionary<string, string>(StringComparer.Ordinal);
    }
}
