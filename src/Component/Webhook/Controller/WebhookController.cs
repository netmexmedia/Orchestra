using Orchestra.Component.HttpFoundation;
using Orchestra.Component.HttpKernel.Attribute;
using Orchestra.Component.Routing.Attribute;
using Orchestra.Contracts.Messenger;
using Orchestra.Contracts.Service;

namespace Orchestra.Component.Webhook.Controller;

[AsController]
public class WebhookController(IMessageBus bus)
{
    [Route("/webhook/{type}", methods: ["POST"])]
    [StatusCode(202)]
    public async Task<object> Handle(string type, Request request, CancellationToken cancellationToken)
    {
        var secret = Environment.GetEnvironmentVariable($"WEBHOOK_SECRET_{type.ToUpperInvariant()}")
                     ?? Environment.GetEnvironmentVariable("WEBHOOK_SECRET")
                     ?? string.Empty;

        var headers = request.Headers.All()
            .Where(kv => kv.Value is not null)
            .ToDictionary(kv => kv.Key, kv => kv.Value!.ToString()!, StringComparer.OrdinalIgnoreCase);

        var parser = new HmacWebhookParser(type);
        var remoteEvent = parser.Parse(request.Content, headers, secret);

        await bus.DispatchAsync(remoteEvent, cancellationToken);

        return new { accepted = true, type, eventName = remoteEvent.Name, id = remoteEvent.Id };
    }
}