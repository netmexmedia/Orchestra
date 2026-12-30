using Orchestra.Component.Translation.Exception;

namespace Orchestra.Component.Translation.Loader;

public class ArrayLoader : ILoader
{
    public IMessageCatalogue Load(object resource, string locale, string domain = TranslationConstants.DefaultDomain)
    {
        ArgumentNullException.ThrowIfNull(resource);
        LocaleValidator.AssertValidLocale(locale);

        var catalogue = new MessageCatalogue(locale);

        if (resource is IDictionary<string, string> flatDict)
        {
            catalogue.Replace(flatDict, domain);
            return catalogue;
        }

        if (resource is IDictionary<string, object?> nestedDict)
        {
            var flattened = new Dictionary<string, string>(StringComparer.Ordinal);
            FlattenDictionary(nestedDict, prefix: null, flattened);
            catalogue.Replace(flattened, domain);
            return catalogue;
        }

        throw new InvalidResourceException(
            resource.GetType().Name,
            $"ArrayLoader expects an IDictionary<string, string> or IDictionary<string, object?>, got \"{resource.GetType().FullName}\".");
    }

    private static void FlattenDictionary(
        IDictionary<string, object?> source,
        string? prefix,
        Dictionary<string, string> target)
    {
        foreach (var (key, value) in source)
        {
            var fullKey = string.IsNullOrEmpty(prefix) ? key : $"{prefix}.{key}";
            if (value is IDictionary<string, object?> childObj)
            {
                FlattenDictionary(childObj, fullKey, target);
            }
            else if (value is IDictionary<string, string> childStr)
            {
                foreach (var (ck, cv) in childStr)
                {
                    target[$"{fullKey}.{ck}"] = cv;
                }
            }
            else
            {
                target[fullKey] = value?.ToString() ?? string.Empty;
            }
        }
    }
}