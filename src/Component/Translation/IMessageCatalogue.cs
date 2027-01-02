namespace Orchestra.Component.Translation;

public interface IMessageCatalogue : IMetadataAware
{
    string Locale { get; }

    IReadOnlyList<string> Domains { get; }

    IMessageCatalogue? FallbackCatalogue { get; }

    IReadOnlyDictionary<string, string> All(string? domain = null);

    IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> AllDomains();

    void Set(string id, string translation, string domain = TranslationConstants.DefaultDomain);

    bool Has(string id, string domain = TranslationConstants.DefaultDomain);

    bool Defines(string id, string domain = TranslationConstants.DefaultDomain);

    string Get(string id, string domain = TranslationConstants.DefaultDomain);

    void Replace(IDictionary<string, string> messages, string domain = TranslationConstants.DefaultDomain);

    void Add(IDictionary<string, string> messages, string domain = TranslationConstants.DefaultDomain);

    void AddCatalogue(IMessageCatalogue catalogue);

    void AddFallbackCatalogue(IMessageCatalogue catalogue);
}