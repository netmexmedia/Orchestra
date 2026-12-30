using System.Text.Json;

namespace Orchestra.Component.Translation.Dumper;

public class JsonFileDumper : FileDumper
{
    protected override string Extension => "json";

    public override string FormatCatalogue(
        IMessageCatalogue messages,
        string domain,
        IDictionary<string, object?>? options = null)
    {
        var domainMessages = messages.All(domain);
        var pretty = options is not null &&
                     options.TryGetValue("json_encoding", out var prettyObj) &&
                     prettyObj is bool b && b;

        return JsonSerializer.Serialize(
            domainMessages,
            new JsonSerializerOptions { WriteIndented = pretty });
    }
}