using System.Xml;
using System.Xml.Linq;
using Orchestra.Component.Translation.Exception;

namespace Orchestra.Component.Translation.Loader;

public class XliffFileLoader : FileLoaderBase
{
    protected override IMessageCatalogue LoadFile(string filePath, string locale, string domain)
    {
        try
        {
            var settings = new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null
            };

            using var reader = XmlReader.Create(filePath, settings);
            var doc = XDocument.Load(reader);
            var root = doc.Root ?? throw new InvalidResourceException(filePath, $"Empty XLIFF document \"{filePath}\".");

            var messages = new Dictionary<string, string>(StringComparer.Ordinal);
            var ns = root.Name.Namespace;
            var version = root.Attribute("version")?.Value ?? "1.2";

            if (version.StartsWith("2.", StringComparison.Ordinal))
            {
                // XLIFF 2.0: <unit id="..."><segment><source>...</source><target>...</target></segment></unit>
                foreach (var unit in root.Descendants(ns + "unit"))
                {
                    var segment = unit.Element(ns + "segment");
                    var source = segment?.Element(ns + "source")?.Value;
                    var target = segment?.Element(ns + "target")?.Value;
                    var key = !string.IsNullOrEmpty(source) ? source : unit.Attribute("id")?.Value;

                    if (!string.IsNullOrEmpty(key) && target is not null)
                    {
                        messages[key] = target;
                    }
                }
            }
            else
            {
                // XLIFF 1.2: <trans-unit id="..." resname="..."><source>...</source><target>...</target></trans-unit>
                foreach (var unit in root.Descendants(ns + "trans-unit"))
                {
                    var source = unit.Element(ns + "source")?.Value;
                    var target = unit.Element(ns + "target")?.Value;
                    var key = unit.Attribute("resname")?.Value
                              ?? (!string.IsNullOrEmpty(source) ? source : unit.Attribute("id")?.Value);

                    if (!string.IsNullOrEmpty(key) && target is not null)
                    {
                        messages[key] = target;
                    }
                }
            }

            var catalogue = new MessageCatalogue(locale);
            catalogue.Replace(messages, domain);
            return catalogue;
        }
        catch (XmlException ex)
        {
            throw new InvalidResourceException(filePath, $"Invalid XLIFF translation file \"{filePath}\": {ex.Message}", ex);
        }
    }
}
