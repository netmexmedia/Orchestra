using System.Globalization;
using Orchestra.Contracts.Config;
using YamlDotNet.Serialization;

namespace Orchestra.Component.Config.Loader;

public sealed class YamlDotNetFileParser : IYamlFileParser
{
    private readonly IDeserializer _deserializer = new DeserializerBuilder().Build();

    public Dictionary<string, object?> ParseFile(string filePath)
    {
        using var stream = File.OpenRead(filePath);
        return ParseStream(stream);
    }

    public Dictionary<string, object?> ParseStream(Stream stream)
    {
        using var reader = new StreamReader(stream);
        var raw = _deserializer.Deserialize<object>(reader);
        return Normalize(raw) as Dictionary<string, object?>
               ?? new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
    }

    private static object? Normalize(object? node) => node switch
    {
        IDictionary<object, object> dict => dict.ToDictionary(
            k => k.Key.ToString() ?? string.Empty,
            v => Normalize(v.Value),
            StringComparer.OrdinalIgnoreCase),
        IEnumerable<object> list => list.Select(Normalize).ToList(),
        string s => NormalizeScalar(s),
        _ => node
    };

    private static object NormalizeScalar(string s)
    {
        if (bool.TryParse(s, out var b))
            return b;

        if (int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var i))
            return i;

        if (long.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var l))
            return l;

        if (double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var d))
            return d;

        return s;
    }
}