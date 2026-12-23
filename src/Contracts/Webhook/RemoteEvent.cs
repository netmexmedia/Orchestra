using System.Text.Json;

namespace Orchestra.Contracts.Webhook;

public record RemoteEvent(string Name, string Id, JsonElement Payload);