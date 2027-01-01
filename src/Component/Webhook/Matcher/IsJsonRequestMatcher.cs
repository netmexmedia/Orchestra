using System.Text.Json;

namespace Orchestra.Component.Webhook.Matcher;

public sealed class IsJsonRequestMatcher(bool requireContentTypeHeader = false) : IRequestMatcher
{
    public bool Matches(WebhookRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var contentType = request.GetHeader(WebhookConstants.ContentTypeHeader);
        if (string.IsNullOrWhiteSpace(contentType))
        {
            if (requireContentTypeHeader)
            {
                return false;
            }
        }
        else
        {
            var mediaType = contentType.Split(';', 2)[0].Trim();
            var isJsonMediaType =
                mediaType.Equals("application/json", StringComparison.OrdinalIgnoreCase) ||
                mediaType.EndsWith("+json", StringComparison.OrdinalIgnoreCase);

            if (!isJsonMediaType)
            {
                return false;
            }
        }

        if (string.IsNullOrWhiteSpace(request.RawBody))
        {
            return false;
        }

        try
        {
            using var doc = JsonDocument.Parse(request.RawBody);
            return doc.RootElement.ValueKind == JsonValueKind.Object;
        }
        catch (JsonException)
        {
            return false;
        }
    }
}