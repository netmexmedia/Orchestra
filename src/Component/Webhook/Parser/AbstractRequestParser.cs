using Orchestra.Component.Webhook.Exception;
using Orchestra.Component.Webhook.Matcher;
using Orchestra.Contracts.Webhook;

namespace Orchestra.Component.Webhook.Parser;

public abstract class AbstractRequestParser(string type = WebhookConstants.DefaultType) : IWebhookRequestParser
{
    public string Type { get; } = string.IsNullOrWhiteSpace(type)
        ? throw new ArgumentException("Webhook parser type cannot be null or whitespace.", nameof(type))
        : type;

    protected virtual IRequestMatcher GetRequestMatcher()
        => new MethodRequestMatcher("POST");

    public RemoteEvent Parse(string rawBody, IReadOnlyDictionary<string, string> headers, string secret)
    {
        ArgumentNullException.ThrowIfNull(headers);

        var request = new WebhookRequest("POST", "/", rawBody, headers);
        return Parse(request, secret);
    }

    public RemoteEvent Parse(WebhookRequest request, string secret)
    {
        ArgumentNullException.ThrowIfNull(request);

        var matcher = GetRequestMatcher();
        if (!matcher.Matches(request))
        {
            throw new RejectWebhookException(
                WebhookConstants.RejectedStatusCode,
                $"Webhook request for '{Type}' did not match required request constraints.");
        }

        return DoParse(request, secret);
    }

    protected abstract RemoteEvent DoParse(WebhookRequest request, string secret);
}