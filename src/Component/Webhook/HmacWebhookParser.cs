using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Orchestra.Component.Webhook.Exception;
using Orchestra.Contracts.Security;
using Orchestra.Contracts.Security.Exception;
using Orchestra.Contracts.Webhook;

namespace Orchestra.Component.Webhook;

public class HmacWebhookParser(string type = WebhookConstants.DefaultType) : IWebhookRequestParser
{
    public string Type { get; } = type;

    public RemoteEvent Parse(string rawBody, IReadOnlyDictionary<string, string> headers, string secret)
    {
        ArgumentNullException.ThrowIfNull(headers);

        if (!string.IsNullOrWhiteSpace(secret))
        {
            var sigHeader = headers.FirstOrDefault(h =>
                h.Key.Equals(WebhookConstants.HubSignature256Header, StringComparison.OrdinalIgnoreCase) ||
                h.Key.Equals(WebhookConstants.SignatureHeader, StringComparison.OrdinalIgnoreCase)).Value;

            if (string.IsNullOrWhiteSpace(sigHeader))
                throw new AuthenticationException("Missing webhook signature header.");

            var expectedHex = WebhookConstants.Sha256Prefix + Convert.ToHexStringLower(
                HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes(rawBody ?? string.Empty)));

            var a = Encoding.UTF8.GetBytes(expectedHex);
            var b = Encoding.UTF8.GetBytes(sigHeader.Trim().ToLowerInvariant());
            if (a.Length != b.Length || !CryptographicOperations.FixedTimeEquals(a, b))
                throw new AuthenticationException("Invalid webhook HMAC signature.");
        }

        JsonElement root;
        try
        {
            using var doc = JsonDocument.Parse(string.IsNullOrWhiteSpace(rawBody) ? "{}" : rawBody);
            root = doc.RootElement.Clone();
        }
        catch (JsonException ex)
        {
            throw new InvalidWebhookPayloadException($"Invalid webhook JSON payload: {ex.Message}", ex);
        }

        var eventName = root.TryGetProperty(WebhookConstants.TypeProperty, out var t) ? t.GetString() ?? Type
            : root.TryGetProperty(WebhookConstants.EventProperty, out var e) ? e.GetString() ?? Type
            : Type;

        var eventId = root.TryGetProperty(WebhookConstants.IdProperty, out var id) ? id.ToString() : Guid.NewGuid().ToString("N");

        return new RemoteEvent(eventName, eventId, root);
    }
}
