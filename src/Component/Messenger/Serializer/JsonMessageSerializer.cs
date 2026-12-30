using System.Text.Json;
using Orchestra.Component.Messenger.Exception;
using Orchestra.Contracts.Messenger;

namespace Orchestra.Component.Messenger.Serializer;

public sealed class JsonMessageSerializer(
    JsonSerializerOptions? options = null,
    Func<string, Type?>? typeResolver = null) : IMessageSerializer
{
    private readonly JsonSerializerOptions _options = options ?? new JsonSerializerOptions(JsonSerializerDefaults.Web);

    public EncodedEnvelope Encode(Envelope envelope)
    {
        ArgumentNullException.ThrowIfNull(envelope);

        var messageType = envelope.Message.GetType();
        var body = JsonSerializer.Serialize(envelope.Message, messageType, _options);

        var serializedStamps = envelope.Stamps
            .Select(s => new SerializedStamp(
                s.GetType().AssemblyQualifiedName ?? s.GetType().FullName!,
                JsonSerializer.Serialize(s, s.GetType(), _options)))
            .ToList();

        var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["type"] = messageType.AssemblyQualifiedName ?? messageType.FullName!,
            ["stamps"] = JsonSerializer.Serialize(serializedStamps, _options),
            ["Content-Type"] = "application/json"
        };

        return new EncodedEnvelope(body, headers);
    }

    public Envelope Decode(EncodedEnvelope encodedEnvelope)
    {
        ArgumentNullException.ThrowIfNull(encodedEnvelope);

        if (!encodedEnvelope.Headers.TryGetValue("type", out var typeName) || string.IsNullOrWhiteSpace(typeName))
            throw new MessageDecodingFailedException("Missing \"type\" header in encoded envelope.");

        var messageType = ResolveType(typeName)
            ?? throw new MessageDecodingFailedException($"Could not resolve message type \"{typeName}\".");

        object message;
        try
        {
            message = JsonSerializer.Deserialize(encodedEnvelope.Body, messageType, _options)
                ?? throw new MessageDecodingFailedException($"Deserialized message of type \"{typeName}\" was null.");
        }
        catch (System.Exception ex) when (ex is not MessageDecodingFailedException)
        {
            throw new MessageDecodingFailedException($"Failed to deserialize message of type \"{typeName}\": {ex.Message}", ex);
        }

        var stamps = new List<IStamp>();
        if (encodedEnvelope.Headers.TryGetValue("stamps", out var stampsJson) && !string.IsNullOrWhiteSpace(stampsJson))
        {
            try
            {
                var serializedStamps = JsonSerializer.Deserialize<List<SerializedStamp>>(stampsJson, _options) ?? [];
                foreach (var entry in serializedStamps)
                {
                    var stampType = ResolveType(entry.Type);
                    if (stampType is null || !typeof(IStamp).IsAssignableFrom(stampType))
                        continue;

                    if (JsonSerializer.Deserialize(entry.Payload, stampType, _options) is IStamp stamp)
                        stamps.Add(stamp);
                }
            }
            catch (System.Exception ex)
            {
                throw new MessageDecodingFailedException($"Failed to deserialize envelope stamps: {ex.Message}", ex);
            }
        }

        return new Envelope(message, stamps);
    }

    private Type? ResolveType(string typeName)
    {
        if (typeResolver is not null)
        {
            var resolved = typeResolver(typeName);
            if (resolved is not null)
                return resolved;
        }

        var direct = Type.GetType(typeName, throwOnError: false);
        if (direct is not null)
            return direct;

        foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
        {
            var found = asm.GetType(typeName, throwOnError: false);
            if (found is not null)
                return found;
        }

        return null;
    }

    private sealed record SerializedStamp(string Type, string Payload);
}
