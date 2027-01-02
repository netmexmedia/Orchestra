using System.Text.Json;
using Orchestra.Contracts.Cache.Exception;

namespace Orchestra.Component.Cache.Marshaller;

public sealed class JsonCacheMarshaller : ICacheMarshaller
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };

    public static JsonCacheMarshaller Default { get; } = new();

    public byte[] Marshall(CacheEnvelope envelope)
    {
        ArgumentNullException.ThrowIfNull(envelope);
        return JsonSerializer.SerializeToUtf8Bytes(envelope, SerializerOptions);
    }

    public CacheEnvelope Unmarshall(ReadOnlySpan<byte> payload)
    {
        try
        {
            var envelope = JsonSerializer.Deserialize<CacheEnvelope>(payload, SerializerOptions);
            if (envelope is null)
            {
                throw new CacheException("Cache payload deserialized to null envelope.");
            }

            return envelope;
        }
        catch (JsonException ex)
        {
            throw new CacheException("Failed to deserialize cached payload.", ex);
        }
    }

    public static CacheEnvelope Pack(
        object? value,
        DateTimeOffset? expiry,
        IReadOnlyDictionary<string, object?>? metadata)
    {
        if (value is null)
        {
            return new CacheEnvelope(null, null, expiry, metadata);
        }

        var runtimeType = value.GetType();
        var json = JsonSerializer.Serialize(value, runtimeType, SerializerOptions);
        return new CacheEnvelope(runtimeType.AssemblyQualifiedName, json, expiry, metadata);
    }

    public static object? Unpack(CacheEnvelope envelope)
    {
        if (envelope.TypeName is null || envelope.SerializedValue is null)
        {
            return null;
        }

        var targetType = Type.GetType(envelope.TypeName, throwOnError: false);
        if (targetType is null)
        {
            throw new CacheException($"Unable to resolve cached type \"{envelope.TypeName}\".");
        }

        try
        {
            return JsonSerializer.Deserialize(envelope.SerializedValue, targetType, SerializerOptions);
        }
        catch (JsonException ex)
        {
            throw new CacheException($"Failed to deserialize cached value of type \"{targetType.FullName}\".", ex);
        }
    }
}
