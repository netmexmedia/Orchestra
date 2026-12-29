using System.Text.Json;
using Orchestra.Contracts.Serializer;
using Orchestra.Contracts.Serializer.Exception;

namespace Orchestra.Component.Serializer.Encoder;

public sealed class JsonEncoder : IEncoder, IDecoder
{
    public const string Format = "json";

    public bool SupportsEncoding(string format) =>
        string.Equals(format, Format, StringComparison.OrdinalIgnoreCase);

    public bool SupportsDecoding(string format) =>
        string.Equals(format, Format, StringComparison.OrdinalIgnoreCase);

    public string Encode(object? data, string format, SerializationContext? context = null)
    {
        if (!SupportsEncoding(format))
            throw new UnexpectedValueException($"Format \"{format}\" is not supported by {nameof(JsonEncoder)}.");

        if (data is null)
            return SerializerConstants.NullJsonLiteral;

        var options = new JsonSerializerOptions
        {
            WriteIndented = context?.JsonWriteIndented ?? false
        };

        try
        {
            return JsonSerializer.Serialize(data, options);
        }
        catch (JsonException ex)
        {
            throw new NotEncodableValueException($"Failed to encode value to JSON: {ex.Message}", ex);
        }
    }

    public object? Decode(string data, string format, SerializationContext? context = null)
    {
        if (!SupportsDecoding(format))
            throw new UnexpectedValueException($"Format \"{format}\" is not supported by {nameof(JsonEncoder)}.");

        if (string.IsNullOrWhiteSpace(data))
            throw new NotEncodableValueException("Cannot decode an empty JSON payload.");

        try
        {
            using var doc = JsonDocument.Parse(data, new JsonDocumentOptions
            {
                AllowTrailingCommas = true,
                CommentHandling = JsonCommentHandling.Skip
            });

            return ConvertElement(doc.RootElement);
        }
        catch (JsonException ex)
        {
            throw new NotEncodableValueException($"Syntax error while decoding JSON: {ex.Message}", ex);
        }
    }

    private static object? ConvertElement(JsonElement element)
    {
        return element.ValueKind switch
        {
            JsonValueKind.Null or JsonValueKind.Undefined => null,
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            JsonValueKind.String => element.GetString(),
            JsonValueKind.Number => ConvertNumber(element),
            JsonValueKind.Array => ConvertArray(element),
            JsonValueKind.Object => ConvertObject(element),
            _ => null
        };
    }

    private static object ConvertNumber(JsonElement element)
    {
        if (element.TryGetInt32(out var i32))
            return i32;
        if (element.TryGetInt64(out var i64))
            return i64;
        if (element.TryGetDecimal(out var dec))
            return dec;
        return element.GetDouble();
    }

    private static List<object?> ConvertArray(JsonElement element)
    {
        var list = new List<object?>();
        foreach (var item in element.EnumerateArray())
            list.Add(ConvertElement(item));
        return list;
    }

    private static Dictionary<string, object?> ConvertObject(JsonElement element)
    {
        var dict = new Dictionary<string, object?>(StringComparer.Ordinal);
        foreach (var prop in element.EnumerateObject())
            dict[prop.Name] = ConvertElement(prop.Value);
        return dict;
    }
}
