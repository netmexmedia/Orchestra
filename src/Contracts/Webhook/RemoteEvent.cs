using System.Text.Json;

namespace Orchestra.Contracts.Webhook;

public record RemoteEvent(string Name, string Id, JsonElement Payload)
{
    public bool TryGetProperty(string propertyName, out JsonElement value)
    {
        if (Payload.ValueKind == JsonValueKind.Object && Payload.TryGetProperty(propertyName, out value))
        {
            return true;
        }

        value = default;
        return false;
    }

    public string? GetStringProperty(string propertyName)
    {
        return TryGetProperty(propertyName, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;
    }
}