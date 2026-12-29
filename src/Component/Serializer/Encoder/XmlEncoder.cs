using System.Collections;
using System.Globalization;
using System.Xml;
using System.Xml.Linq;
using Orchestra.Contracts.Serializer;
using Orchestra.Contracts.Serializer.Exception;

namespace Orchestra.Component.Serializer.Encoder;

public sealed class XmlEncoder : IEncoder, IDecoder
{
    public const string Format = "xml";
    public const string RootNodeNameKey = "xml_root_node_name";
    public const string FormatOutputKey = "xml_format_output";
    public const string EncodingKey = "xml_encoding";
    public const string DefaultRootNodeName = "response";

    private static readonly XmlReaderSettings SafeReaderSettings = new()
    {
        DtdProcessing = DtdProcessing.Prohibit,
        XmlResolver = null,
        IgnoreComments = true,
        IgnoreProcessingInstructions = true
    };

    public bool SupportsEncoding(string format) =>
        string.Equals(format, Format, StringComparison.OrdinalIgnoreCase);

    public bool SupportsDecoding(string format) =>
        string.Equals(format, Format, StringComparison.OrdinalIgnoreCase);

    public string Encode(object? data, string format, SerializationContext? context = null)
    {
        if (!SupportsEncoding(format))
            throw new UnexpectedValueException($"Format \"{format}\" is not supported by {nameof(XmlEncoder)}.");

        var rootName = context?.Get<string>(RootNodeNameKey) ?? DefaultRootNodeName;
        var encoding = context?.Get<string>(EncodingKey) ?? "utf-8";
        var formatOutput = context?.Get<bool>(FormatOutputKey, false) ?? false;
        var root = new XElement(SanitizeXmlName(rootName));

        AppendValue(root, data);

        var doc = new XDocument(new XDeclaration("1.0", encoding, null), root);
        var saveOptions = formatOutput ? SaveOptions.None : SaveOptions.DisableFormatting;
        return doc.Declaration + "\n" + doc.Root!.ToString(saveOptions);
    }

    public object? Decode(string data, string format, SerializationContext? context = null)
    {
        if (!SupportsDecoding(format))
            throw new UnexpectedValueException($"Format \"{format}\" is not supported by {nameof(XmlEncoder)}.");

        if (string.IsNullOrWhiteSpace(data))
            throw new NotEncodableValueException("Cannot decode an empty XML payload.");

        try
        {
            using var stringReader = new StringReader(data);
            using var xmlReader = XmlReader.Create(stringReader, SafeReaderSettings);
            var doc = XDocument.Load(xmlReader);
            if (doc.Root is null)
                return null;

            return ParseElement(doc.Root);
        }
        catch (XmlException ex)
        {
            throw new NotEncodableValueException($"Syntax error while decoding XML: {ex.Message}", ex);
        }
    }

    private static void AppendValue(XElement parent, object? value)
    {
        if (value is null)
            return;

        if (value is IDictionary dict)
        {
            foreach (DictionaryEntry entry in dict)
            {
                if (entry.Key is null)
                    continue;

                var keyStr = entry.Key.ToString()!;
                if (keyStr.StartsWith('@') && keyStr.Length > 1 && entry.Value is not null)
                {
                    parent.SetAttributeValue(SanitizeXmlName(keyStr[1..]), FormatScalar(entry.Value));
                    continue;
                }

                if (keyStr == "#" && entry.Value is not null)
                {
                    parent.Value = FormatScalar(entry.Value);
                    continue;
                }

                var keyName = SanitizeXmlName(keyStr);
                if (entry.Value is IEnumerable seq and not string and not IDictionary)
                {
                    foreach (var item in seq)
                    {
                        var child = new XElement(keyName);
                        AppendValue(child, item);
                        parent.Add(child);
                    }
                }
                else
                {
                    var child = new XElement(keyName);
                    AppendValue(child, entry.Value);
                    parent.Add(child);
                }
            }
            return;
        }

        if (value is IEnumerable enumerable and not string)
        {
            foreach (var item in enumerable)
            {
                var itemEl = new XElement("item");
                AppendValue(itemEl, item);
                parent.Add(itemEl);
            }
            return;
        }

        parent.Value = FormatScalar(value);
    }

    private static string FormatScalar(object value) => value switch
    {
        bool b => b ? "true" : "false",
        IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
        _ => value.ToString() ?? string.Empty
    };

    private static object? ParseElement(XElement element)
    {
        var children = element.Elements().ToList();
        var attributes = element.Attributes().Where(a => !a.IsNamespaceDeclaration).ToList();

        if (children.Count == 0 && attributes.Count == 0)
            return string.IsNullOrEmpty(element.Value) ? null : element.Value;

        var dict = new Dictionary<string, object?>(StringComparer.Ordinal);

        foreach (var attr in attributes)
            dict[$"@{attr.Name.LocalName}"] = attr.Value;

        foreach (var group in children.GroupBy(c => c.Name.LocalName))
        {
            var items = group.Select(ParseElement).ToList();
            dict[group.Key] = items.Count == 1 ? items[0] : items;
        }

        if (children.Count == 0 && !string.IsNullOrEmpty(element.Value))
            dict["#"] = element.Value;

        return dict;
    }

    private static string SanitizeXmlName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return "item";

        var sanitized = new char[name.Length];
        for (int i = 0; i < name.Length; i++)
        {
            char c = name[i];
            sanitized[i] = (i == 0 ? XmlConvert.IsStartNCNameChar(c) : XmlConvert.IsNCNameChar(c)) ? c : '_';
        }
        return new string(sanitized);
    }
}
