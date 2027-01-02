namespace Orchestra.Component.Translation.Loader;

public interface ILoader
{
    IMessageCatalogue Load(object resource, string locale, string domain = TranslationConstants.DefaultDomain);
}