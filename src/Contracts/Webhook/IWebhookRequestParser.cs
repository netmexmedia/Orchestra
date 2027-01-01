namespace Orchestra.Contracts.Webhook;

public interface IWebhookRequestParser
{
    string Type { get; }

    RemoteEvent Parse(string rawBody, IReadOnlyDictionary<string, string> headers, string secret);
}