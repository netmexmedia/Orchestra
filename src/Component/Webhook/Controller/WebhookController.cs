using Orchestra.Component.HttpFoundation;
using Orchestra.Component.HttpKernel.Attribute;
using Orchestra.Component.Routing.Attribute;
using Orchestra.Contracts.Messenger;
using Orchestra.Contracts.Service;
using Orchestra.Contracts.Webhook;

namespace Orchestra.Component.Webhook.Controller;

[AsController]
public class WebhookController(IMessageBus bus, IWebhookRequestParser? parser = null)
{
    [Route("/webhook/{type}", methods: [HttpMethods.Post])]
    [StatusCode(WebhookConstants.AcceptedStatusCode)]
    public async Task<object> Handle(string type, Request request, CancellationToken cancellationToken = default)
    {
        var secret = Environment.GetEnvironmentVariable($"{WebhookConstants.SecretEnvPrefix}{type.ToUpperInvariant()}")
                     ?? Environment.GetEnvironmentVariable(WebhookConstants.DefaultSecretEnv)
                     ?? string.Empty;

        var headers = request.Headers.All()
            .Where(kv => kv.Value is not null)
            .ToDictionary(kv => kv.Key, kv => kv.Value!.ToString()!, StringComparer.OrdinalIgnoreCase);

        var activeParser = parser ?? new HmacWebhookParser(type);
        var remoteEvent = activeParser.Parse(request.Content, headers, secret);

        await bus.DispatchAsync(remoteEvent, cancellationToken);

        return new { accepted = true, type, eventName = remoteEvent.Name, id = remoteEvent.Id };
    }
}