using Orchestra.Component.Translation.Exception;

namespace Orchestra.Component.Translation;

public class MessageCatalogue : IMessageCatalogue
{
    private readonly Dictionary<string, Dictionary<string, string>> _messages = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Dictionary<string, object?>> _metadata = new(StringComparer.Ordinal);
    private readonly Lock _lock = new();
    private MessageCatalogue? _parent;

    public string Locale { get; }

    public IMessageCatalogue? FallbackCatalogue { get; private set; }

    public IReadOnlyList<string> Domains
    {
        get
        {
            lock (_lock)
            {
                return _messages.Keys.ToArray();
            }
        }
    }

    public MessageCatalogue(string locale, IDictionary<string, IDictionary<string, string>>? messages = null)
    {
        LocaleValidator.AssertValidLocale(locale);
        Locale = locale;

        if (messages is not null)
        {
            foreach (var (domain, domainMessages) in messages)
            {
                Replace(domainMessages, domain);
            }
        }
    }

    public IReadOnlyDictionary<string, string> All(string? domain = null)
    {
        var activeDomain = domain ?? TranslationConstants.DefaultDomain;
        lock (_lock)
        {
            if (!_messages.TryGetValue(activeDomain, out var map))
                return new Dictionary<string, string>(StringComparer.Ordinal);

            return new Dictionary<string, string>(map, StringComparer.Ordinal);
        }
    }

    public IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> AllDomains()
    {
        lock (_lock)
        {
            var copy = new Dictionary<string, IReadOnlyDictionary<string, string>>(_messages.Count, StringComparer.Ordinal);
            foreach (var (domain, map) in _messages)
            {
                copy[domain] = new Dictionary<string, string>(map, StringComparer.Ordinal);
            }
            return copy;
        }
    }

    public void Set(string id, string translation, string domain = TranslationConstants.DefaultDomain)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(translation);
        ArgumentException.ThrowIfNullOrWhiteSpace(domain);

        lock (_lock)
        {
            GetOrCreateDomain(domain)[id] = translation;
        }
    }

    public bool Has(string id, string domain = TranslationConstants.DefaultDomain)
    {
        if (Defines(id, domain))
            return true;

        return FallbackCatalogue?.Has(id, domain) ?? false;
    }

    public bool Defines(string id, string domain = TranslationConstants.DefaultDomain)
    {
        ArgumentNullException.ThrowIfNull(id);
        lock (_lock)
        {
            return _messages.TryGetValue(domain, out var map) && map.ContainsKey(id);
        }
    }

    public string Get(string id, string domain = TranslationConstants.DefaultDomain)
    {
        ArgumentNullException.ThrowIfNull(id);
        lock (_lock)
        {
            if (_messages.TryGetValue(domain, out var map) && map.TryGetValue(id, out var value))
                return value;
        }

        if (FallbackCatalogue is not null)
            return FallbackCatalogue.Get(id, domain);

        return id;
    }

    public void Replace(IDictionary<string, string> messages, string domain = TranslationConstants.DefaultDomain)
    {
        ArgumentNullException.ThrowIfNull(messages);
        ArgumentException.ThrowIfNullOrWhiteSpace(domain);

        lock (_lock)
        {
            _messages.Remove(domain);
            AddInternal(messages, domain);
        }
    }

    public void Add(IDictionary<string, string> messages, string domain = TranslationConstants.DefaultDomain)
    {
        ArgumentNullException.ThrowIfNull(messages);
        ArgumentException.ThrowIfNullOrWhiteSpace(domain);

        lock (_lock)
        {
            AddInternal(messages, domain);
        }
    }

    public void AddCatalogue(IMessageCatalogue catalogue)
    {
        ArgumentNullException.ThrowIfNull(catalogue);
        if (!string.Equals(catalogue.Locale, Locale, StringComparison.Ordinal))
        {
            throw new LogicException($"Cannot add a catalogue for locale \"{catalogue.Locale}\" as the current locale for this catalogue is \"{Locale}\".");
        }

        foreach (var domain in catalogue.Domains)
        {
            Add(new Dictionary<string, string>(catalogue.All(domain), StringComparer.Ordinal), domain);
        }

        if (catalogue is MessageCatalogue concrete)
        {
            lock (concrete._lock)
            {
                foreach (var (domain, metaMap) in concrete._metadata)
                {
                    foreach (var (key, val) in metaMap)
                    {
                        SetMetadata(key, val, domain);
                    }
                }
            }
        }
    }

    public void AddFallbackCatalogue(IMessageCatalogue catalogue)
    {
        ArgumentNullException.ThrowIfNull(catalogue);

        // Guard against circular fallback chains
        IMessageCatalogue? cursor = this;
        while (cursor is not null)
        {
            if (ReferenceEquals(cursor, catalogue) || string.Equals(cursor.Locale, catalogue.Locale, StringComparison.Ordinal))
            {
                throw new LogicException($"Circular reference detected when adding a fallback catalogue for locale \"{catalogue.Locale}\".");
            }
            cursor = (cursor as MessageCatalogue)?._parent;
        }

        if (catalogue is MessageCatalogue concrete)
        {
            concrete._parent = this;
        }

        FallbackCatalogue = catalogue;
    }

    public object? GetMetadata(string key = "", string domain = TranslationConstants.DefaultDomain)
    {
        lock (_lock)
        {
            if (!_metadata.TryGetValue(domain, out var domainMeta))
                return null;

            if (string.IsNullOrEmpty(key))
                return new Dictionary<string, object?>(domainMeta, StringComparer.Ordinal);

            return domainMeta.GetValueOrDefault(key);
        }
    }

    public void SetMetadata(string key, object? value, string domain = TranslationConstants.DefaultDomain)
    {
        ArgumentNullException.ThrowIfNull(key);
        ArgumentException.ThrowIfNullOrWhiteSpace(domain);

        lock (_lock)
        {
            if (!_metadata.TryGetValue(domain, out var domainMeta))
            {
                domainMeta = new Dictionary<string, object?>(StringComparer.Ordinal);
                _metadata[domain] = domainMeta;
            }
            domainMeta[key] = value;
        }
    }

    public void DeleteMetadata(string key = "", string domain = TranslationConstants.DefaultDomain)
    {
        lock (_lock)
        {
            if (!_metadata.TryGetValue(domain, out var domainMeta))
                return;

            if (string.IsNullOrEmpty(key))
                _metadata.Remove(domain);
            else
                domainMeta.Remove(key);
        }
    }

    private void AddInternal(IDictionary<string, string> messages, string domain)
    {
        var map = GetOrCreateDomain(domain);
        foreach (var (id, translation) in messages)
        {
            map[id] = translation;
        }
    }

    private Dictionary<string, string> GetOrCreateDomain(string domain)
    {
        if (!_messages.TryGetValue(domain, out var map))
        {
            map = new Dictionary<string, string>(StringComparer.Ordinal);
            _messages[domain] = map;
        }
        return map;
    }
}
