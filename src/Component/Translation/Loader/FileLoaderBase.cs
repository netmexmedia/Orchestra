using Orchestra.Component.Translation.Exception;

namespace Orchestra.Component.Translation.Loader;

public abstract class FileLoaderBase : ILoader
{
    public IMessageCatalogue Load(object resource, string locale, string domain = TranslationConstants.DefaultDomain)
    {
        if (resource is not string filePath || string.IsNullOrWhiteSpace(filePath))
        {
            throw new InvalidResourceException(
                resource?.ToString() ?? string.Empty,
                $"{GetType().Name} expects a non-empty file path string.");
        }

        if (!File.Exists(filePath))
        {
            throw new NotFoundResourceException(filePath, $"Resource \"{filePath}\" not found.");
        }

        LocaleValidator.AssertValidLocale(locale);
        return LoadFile(filePath, locale, domain);
    }

    protected abstract IMessageCatalogue LoadFile(string filePath, string locale, string domain);
}