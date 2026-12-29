using Orchestra.Contracts.Serializer;
using Orchestra.Contracts.Serializer.Exception;

namespace Orchestra.Component.Serializer.Encoder;

public sealed class ChainDecoder(IEnumerable<IDecoder> decoders) : IDecoder
{
    private readonly IReadOnlyList<IDecoder> _decoders = decoders.ToList();

    public bool SupportsDecoding(string format) =>
        _decoders.Any(d => d.SupportsDecoding(format));

    public object? Decode(string data, string format, SerializationContext? context = null)
    {
        var decoder = _decoders.FirstOrDefault(d => d.SupportsDecoding(format))
                      ?? throw new UnexpectedValueException($"No decoder found for format \"{format}\".");

        return decoder.Decode(data, format, context);
    }
}