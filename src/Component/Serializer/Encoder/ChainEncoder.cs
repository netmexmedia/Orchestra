using Orchestra.Contracts.Serializer;
using Orchestra.Contracts.Serializer.Exception;

namespace Orchestra.Component.Serializer.Encoder;

public sealed class ChainEncoder(IEnumerable<IEncoder> encoders) : IEncoder
{
    private readonly IReadOnlyList<IEncoder> _encoders = encoders.ToList();

    public bool SupportsEncoding(string format) =>
        _encoders.Any(e => e.SupportsEncoding(format));

    public string Encode(object? data, string format, SerializationContext? context = null)
    {
        var encoder = _encoders.FirstOrDefault(e => e.SupportsEncoding(format))
                      ?? throw new UnexpectedValueException($"No encoder found for format \"{format}\".");

        return encoder.Encode(data, format, context);
    }
}