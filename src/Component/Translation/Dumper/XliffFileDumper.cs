using System.Xml.Linq;

namespace Orchestra.Component.Translation.Dumper;

public class XliffFileDumper : FileDumper
{
    protected override string Extension => "xlf";

    public override string FormatCatalogue(
        IMessageCatalogue messages,
        string domain,
        IDictionary<string, object?>? options = null)
    {
        var sourceLang = options is not null &&
                         options.TryGetValue("default_locale", out var dl) &&
                         dl is string s && !string.IsNullOrWhiteSpace(s)
            ? s
            : TranslationConstants.DefaultLocale;

        XNamespace ns = "urn:oasis:names:tc:xliff:document:1.2";
        var body = new XElement(ns + "body");
        var id = 1;

        foreach (var (key, value) in messages.All(domain))
        {
            body.Add(new XElement(
                ns + "trans-unit",
                new XAttribute("id", id++),
                new XAttribute("resname", key),
                new XElement(ns + "source", key),
                new XElement(ns + "target", value)));
        }

        var doc = new XDocument(
            new XDeclaration("1.0", "utf-8", null),
            new XElement(
                ns + "xliff",
                new XAttribute("version", "1.2"),
                new XElement(
                    ns + "file",
                    new XAttribute("source-language", sourceLang),
                    new XAttribute("target-language", messages.Locale),
                    new XAttribute("datatype", "plaintext"),
                    new XAttribute("original", "file.ext"),
                    body)));

        return doc.ToString();
    }
}