using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Orchestra.Contracts.Security;
using Orchestra.Contracts.Webhook;

namespace Orchestra.Component.Webhook;

public class HmacWebhookParser(string type = "default") : IWebhookRequestParser
{
    public string Type { get; } = type;

    public RemoteEvent Parse(string rawBody, IReadOnlyDictionary<string, string> headers, string secret)
    {
        if (!string.IsNullOrWhiteSpace(secret))
        {
            var sigHeader = headers.FirstOrDefault(h =>
                h.Key.Equals("X-Hub-Signature-256", StringComparison.OrdinalIgnoreCase) ||
                h.Key.Equals("X-Signature", StringComparison.OrdinalIgnoreCase)).Value;

            if (string.IsNullOrWhiteSpace(sigHeader))
                throw new AuthenticationException("Missing webhook signature header.");

            var expectedHex = "sha256=" + Convert.ToHexString(
                HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes(rawBody))).ToLowerInvariant();

            var a = Encoding.UTF8.GetBytes(expectedHex);
            var b = Encoding.UTF8.GetBytes(sigHeader.Trim().ToLowerInvariant());
            if (a.Length != b.Length || !CryptographicOperations.FixedTimeEquals(a, b))
                throw new AuthenticationException("Invalid webhook HMAC signature.");
        }

        using var doc = JsonDocument.Parse(string.IsNullOrWhiteSpace(rawBody) ? "{}" : rawBody);
        var root = doc.RootElement.Clone();

        var eventName = root.TryGetProperty("type", out var t) ? t.GetString() ?? Type
            : root.TryGetProperty("event", out var e) ? e.GetString() ?? Type
            : Type;

        var eventId = root.TryGetProperty("id", out var id) ? id.ToString() : Guid.NewGuid().ToString("N");

        return new RemoteEvent(eventName, eventId, root);
    }
}