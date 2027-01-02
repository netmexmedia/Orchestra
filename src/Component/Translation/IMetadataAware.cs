namespace Orchestra.Component.Translation;

public interface IMetadataAware
{
    object? GetMetadata(string key = "", string domain = TranslationConstants.DefaultDomain);

    void SetMetadata(string key, object? value, string domain = TranslationConstants.DefaultDomain);

    void DeleteMetadata(string key = "", string domain = TranslationConstants.DefaultDomain);
}