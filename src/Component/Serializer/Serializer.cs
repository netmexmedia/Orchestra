using System.Collections.Concurrent;
using Orchestra.Component.Serializer.Encoder;
using Orchestra.Component.Serializer.Normalizer;
using Orchestra.Contracts.Serializer;
using Orchestra.Contracts.Serializer.Exception;

namespace Orchestra.Component.Serializer;

public class Serializer : ISerializer, INormalizer, IDenormalizer, IEncoder, IDecoder
{
    private readonly IReadOnlyList<INormalizer> _normalizers;
    private readonly IReadOnlyList<IDenormalizer> _denormalizers;
    private readonly IEncoder _encoder;
    private readonly IDecoder _decoder;
    private readonly ConcurrentDictionary<(Type Type, string? Format), INormalizer?> _normalizerCache = new();
    private readonly ConcurrentDictionary<(Type Type, string? Format), IDenormalizer?> _denormalizerCache = new();

    public Serializer(
        IEnumerable<object>? normalizers = null,
        IEnumerable<object>? encoders = null)
    {
        var normList = (normalizers ?? CreateDefaultNormalizers()).ToList();
        var encList = (encoders ?? CreateDefaultEncoders()).ToList();

        _normalizers = normList.OfType<INormalizer>().ToList();
        _denormalizers = normList.OfType<IDenormalizer>().ToList();
        _encoder = new ChainEncoder(encList.OfType<IEncoder>());
        _decoder = new ChainDecoder(encList.OfType<IDecoder>());

        foreach (var item in normList)
        {
            if (item is INormalizerAware normAware)
                normAware.SetNormalizer(this);
            if (item is IDenormalizerAware denormAware)
                denormAware.SetDenormalizer(this);
            if (item is ISerializerAware serAware)
                serAware.SetSerializer(this);
        }

        foreach (var item in encList)
        {
            if (item is ISerializerAware serAware)
                serAware.SetSerializer(this);
        }
    }

    public static IReadOnlyList<object> CreateDefaultNormalizers() =>
    [
        new ProblemDetailsNormalizer(),
        new DateTimeNormalizer(),
        new DateIntervalNormalizer(),
        new BackedEnumNormalizer(),
        new GuidNormalizer(),
        new UriNormalizer(),
        new ByteArrayNormalizer(),
        new ScalarNormalizer(),
        new CollectionNormalizer(),
        new ObjectNormalizer()
    ];

    public static IReadOnlyList<object> CreateDefaultEncoders() =>
    [
        new JsonEncoder(),
        new XmlEncoder(),
        new CsvEncoder()
    ];

    public string Serialize(object? data, IReadOnlyCollection<string>? groups = null)
    {
        var context = groups is { Count: > 0 }
            ? new SerializationContext().WithGroups(groups)
            : null;

        return Serialize(data, JsonEncoder.Format, context);
    }

    public string Serialize(object? data, string format, IDictionary<string, object?>? context = null) =>
        Serialize(data, format, ToSerializationContext(context));

    public T? Deserialize<T>(string data, string format, IDictionary<string, object?>? context = null) =>
        Deserialize<T>(data, format, ToSerializationContext(context));

    public object? Deserialize(string data, Type type, string format, IDictionary<string, object?>? context = null) =>
        Deserialize(data, type, format, ToSerializationContext(context));

    public string Serialize(object? data, string format, SerializationContext? context)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(format);

        if (!_encoder.SupportsEncoding(format))
            throw new UnexpectedValueException($"Serialization for the format \"{format}\" is not supported.");

        var normalized = Normalize(data, format, context);
        return Encode(normalized, format, context);
    }

    public T? Deserialize<T>(string data, string format, SerializationContext? context)
    {
        var result = Deserialize(data, typeof(T), format, context);
        return result is null ? default : (T)result;
    }

    public object? Deserialize(string data, Type type, string format, SerializationContext? context)
    {
        ArgumentNullException.ThrowIfNull(type);
        ArgumentException.ThrowIfNullOrWhiteSpace(format);

        if (!_decoder.SupportsDecoding(format))
            throw new UnexpectedValueException($"Deserialization for the format \"{format}\" is not supported.");

        var decoded = Decode(data, format, context);
        return Denormalize(decoded, type, format, context);
    }

    public object? Normalize(object? data, string? format = null, SerializationContext? context = null)
    {
        if (data is null)
            return null;

        var type = data.GetType();
        if (ScalarTypeConverter.IsPrimitiveScalar(type))
            return data;

        var normalizer = GetNormalizer(data, format, context)
            ?? throw new NotNormalizableValueException($"Could not normalize object of type \"{type.FullName}\", no supporting normalizer found.");

        return normalizer.Normalize(data, format, context);
    }

    public object? Denormalize(object? data, Type type, string? format = null, SerializationContext? context = null)
    {
        ArgumentNullException.ThrowIfNull(type);

        if (data is null)
        {
            if (type.IsValueType && Nullable.GetUnderlyingType(type) is null)
            {
                throw NotNormalizableValueException.CreateForUnexpectedDataType(
                    $"Cannot denormalize null into non-nullable type \"{type.FullName}\".",
                    null,
                    [type.FullName ?? type.Name]);
            }
            return null;
        }

        if (ScalarTypeConverter.IsPrimitiveScalar(type))
            return ScalarTypeConverter.ConvertToTarget(data, type);

        var nonNullType = Nullable.GetUnderlyingType(type) ?? type;
        var denormalizer = GetDenormalizer(data, nonNullType, format, context)
            ?? throw new NotNormalizableValueException($"Could not denormalize data into type \"{type.FullName}\", no supporting denormalizer found.");

        return denormalizer.Denormalize(data, type, format, context);
    }

    public bool SupportsNormalization(object? data, string? format = null, SerializationContext? context = null) =>
        data is null || ScalarTypeConverter.IsPrimitiveScalar(data.GetType()) || GetNormalizer(data, format, context) is not null;

    public bool SupportsDenormalization(object? data, Type type, string? format = null, SerializationContext? context = null)
    {
        var nonNullType = Nullable.GetUnderlyingType(type) ?? type;
        return ScalarTypeConverter.IsPrimitiveScalar(nonNullType) || GetDenormalizer(data, nonNullType, format, context) is not null;
    }

    public IReadOnlyDictionary<Type, bool> GetSupportedTypes(string? format) =>
        new Dictionary<Type, bool> { [typeof(object)] = false };

    public string Encode(object? data, string format, SerializationContext? context = null) =>
        _encoder.Encode(data, format, context);

    public object? Decode(string data, string format, SerializationContext? context = null) =>
        _decoder.Decode(data, format, context);

    public bool SupportsEncoding(string format) =>
        _encoder.SupportsEncoding(format);

    public bool SupportsDecoding(string format) =>
        _decoder.SupportsDecoding(format);

    private static SerializationContext? ToSerializationContext(IDictionary<string, object?>? context)
    {
        if (context is null)
            return null;

        if (context is SerializationContext existing)
            return existing;

        if (context.Count == 0)
            return null;

        var sc = new SerializationContext();
        foreach (var (key, value) in context)
            sc.Set(key, value);
        return sc;
    }

    private INormalizer? GetNormalizer(object data, string? format, SerializationContext? context)
    {
        var type = data.GetType();
        if (_normalizerCache.TryGetValue((type, format), out var cached) && cached is not null)
            return cached;

        foreach (var normalizer in _normalizers)
        {
            if (normalizer.SupportsNormalization(data, format, context))
            {
                if (IsTypeCacheable(normalizer.GetSupportedTypes(format), type))
                    _normalizerCache[(type, format)] = normalizer;

                return normalizer;
            }
        }

        return null;
    }

    private IDenormalizer? GetDenormalizer(object? data, Type type, string? format, SerializationContext? context)
    {
        if (_denormalizerCache.TryGetValue((type, format), out var cached) && cached is not null)
            return cached;

        foreach (var denormalizer in _denormalizers)
        {
            if (denormalizer.SupportsDenormalization(data, type, format, context))
            {
                if (IsTypeCacheable(denormalizer.GetSupportedTypes(format), type))
                    _denormalizerCache[(type, format)] = denormalizer;

                return denormalizer;
            }
        }

        return null;
    }

    private static bool IsTypeCacheable(IReadOnlyDictionary<Type, bool> supportedTypes, Type concreteType)
    {
        if (supportedTypes.TryGetValue(concreteType, out var exactCacheable))
            return exactCacheable;

        foreach (var (supportedType, cacheable) in supportedTypes)
        {
            if (cacheable && supportedType != typeof(object) && supportedType.IsAssignableFrom(concreteType))
                return true;
        }

        return false;
    }
}
