using System.Text.Json;
using Orchestra.Component.Translation.Exception;

namespace Orchestra.Component.Translation.Loader;

public class JsonFileLoader : FileLoaderBase
{
    protected override IMessageCatalogue LoadFile(string filePath, string locale, string domain)
    {
        try
        {
            var json = File.ReadAllText(filePath);
            using var doc = JsonDocument.Parse(json);

            if (doc.RootElement.ValueKind != JsonValueKind.Object)
            {
                throw new InvalidResourceException(
                    filePath,
                    $"Invalid JSON translation catalog \"{filePath}\": root element must be a JSON object.");
            }

            var messages = new Dictionary<string, string>(StringComparer.Ordinal);
            FlattenElement(doc.RootElement, prefix: null, messages);

            var catalogue = new MessageCatalogue(locale);
            catalogue.Replace(messages, domain);
            return catalogue;
        }
        catch (JsonException ex)
        {
            throw new InvalidResourceException(filePath, $"Invalid JSON translation catalog \"{filePath}\": {ex.Message}", ex);
        }
    }

    private static void FlattenElement(JsonElement element, string? prefix, Dictionary<string, string> target)
    {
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