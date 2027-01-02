using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Orchestra.Component.Webhook.Exception;
using Orchestra.Component.Webhook.Matcher;
using Orchestra.Contracts.Webhook;

namespace Orchestra.Component.Webhook.Parser;

public class HmacWebhookParser(
    string type = WebhookConstants.DefaultType,
    bool allowEmptySecret = false) : AbstractRequestParser(type)
{
    public bool AllowEmptySecret { get; } = allowEmptySecret;

    protected override IRequestMatcher GetRequestMatcher()
        => new MethodRequestMatcher("POST");

    protected override RemoteEvent DoParse(WebhookRequest request, string secret)
    {
        if (string.IsNullOrWhiteSpace(secret))
        {
            if (!AllowEmptySecret)
            {
                throw new RejectWebhookException(
                    WebhookConstants.RejectedStatusCode,
                    $"Webhook secret is not configured for '{Type}'.");
            }
        }
        else
        {
            VerifySignature(request, secret);
        }

        JsonElement root;
        try
        {
            var body = string.IsNullOrWhiteSpace(request.RawBody) ? "{}" : request.RawBody;
            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
            {
                throw new InvalidWebhookPayloadException("Webhook JSON payload must be a JSON object.");
            }

            root = doc.RootElement.Clone();
        }
        catch (JsonException ex)
        {
            throw new InvalidWebhookPayloadException($"Invalid webhook JSON payload: {ex.Message}", ex);
        }

        var eventName = ExtractStringProperty(root, WebhookConstants.TypeProperty)
                        ?? ExtractStringProperty(root, WebhookConstants.EventProperty)
                        ?? Type;

        var eventId = ExtractEventId(root) ?? Guid.NewGuid().ToString("N");

        return new RemoteEvent(eventName, eventId, root);
    }

    private static void VerifySignature(WebhookRequest request, string secret)
    {
        // Deterministic lookup precedence: X-Hub-Signature-256 first, then X-Signature.
        var hubSig = request.GetHeader(WebhookConstants.HubSignature256Header);
        var genericSig = request.GetHeader(WebhookConstants.SignatureHeader);

        string providedHex;
        if (!string.IsNullOrWhiteSpace(hubSig))
        {
            var trimmed = hubSig.Trim();
            if (!trimmed.StartsWith(WebhookConstants.Sha256Prefix, StringComparison.OrdinalIgnoreCase))
            {
                throw new RejectWebhookException(
                    WebhookConstants.RejectedStatusCode,
                    $"Invalid '{WebhookConstants.HubSignature256Header}' format; expected '{WebhookConstants.Sha256Prefix}' prefix.");
            }

            providedHex = trimmed[WebhookConstants.Sha256Prefix.Length..];
        }
        else if (!string.IsNullOrWhiteSpace(genericSig))
        {
            var trimmed = genericSig.Trim();
            providedHex = trimmed.StartsWith(WebhookConstants.Sha256Prefix, StringComparison.OrdinalIgnoreCase)
                ? trimmed[WebhookConstants.Sha256Prefix.Length..]
                : trimmed;
        }
        else
        {
            throw new RejectWebhookException(
                WebhookConstants.RejectedStatusCode,
                "Missing webhook signature header.");
        }

        var expectedHex = Convert.ToHexStringLower(
            HMACSHA256.HashData(
                Encoding.UTF8.GetBytes(secret),
                Encoding.UTF8.GetBytes(request.RawBody)));

        var expectedBytes = Encoding.UTF8.GetBytes(expectedHex);
        var providedBytes = Encoding.UTF8.GetBytes(providedHex.ToLowerInvariant());

        if (expectedBytes.Length != providedBytes.Length ||
            !CryptographicOperations.FixedTimeEquals(expectedBytes, providedBytes))
        {
            throw new RejectWebhookException(
                WebhookConstants.RejectedStatusCode,
                "Invalid webhook HMAC signature.");
        }
    }

    private static string? ExtractStringProperty(JsonElement root, string propertyName)
    {
        if (!root.TryGetProperty(propertyName, out var prop) || prop.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        var value = prop.GetString();
        return string.IsNullOrWhiteSpace(value) ? null : value;
    }

    private static string? ExtractEventId(JsonElement root)
    {
        if (!root.TryGetProperty(WebhookConstants.IdProperty, out var idProp))
        {
            return null;
        }

        return idProp.ValueKind switch
        {
            JsonValueKind.String => string.IsNullOrWhiteSpace(idProp.GetString()) ? null : idProp.GetString(),
            JsonValueKind.Number => idProp.GetRawText(),
            _ => null
        };
    }
}
