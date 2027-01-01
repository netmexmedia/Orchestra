using Orchestra.Component.HttpFoundation;
using Orchestra.Component.HttpKernel.Attribute;
using Orchestra.Component.Routing.Attribute;
using Orchestra.Component.Webhook.Messenger;
using Orchestra.Component.Webhook.Parser;
using Orchestra.Contracts.Messenger;
using Orchestra.Contracts.Service;
using Orchestra.Contracts.Webhook;

namespace Orchestra.Component.Webhook.Controller;

[AsController]
public class WebhookController
{
    private readonly IMessageBus _bus;
    private readonly WebhookParserRegistry _registry;

    public WebhookController(IMessageBus bus, WebhookParserRegistry? registry = null, IWebhookRequestParser? parser = null)
    {
        _bus = bus ?? throw new ArgumentNullException(nameof(bus));
        _registry = registry ?? new WebhookParserRegistry(parser is not null ? [parser] : null);
    }

    [Route("/webhook/{type}", methods: [HttpMethods.Post])]
    [StatusCode(WebhookConstants.AcceptedStatusCode)]
    public async Task<object> Handle(string type, Request request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var registration = _registry.Resolve(type);
        var webhookRequest = WebhookRequest.FromHttpRequest(request);

        var remoteEvent = registration.Parser is AbstractRequestParser abstractParser
            ? abstractParser.Parse(webhookRequest, registration.Secret)
            : registration.Parser.Parse(webhookRequest.RawBody, webhookRequest.Headers, registration.Secret);

        await _bus.DispatchAsync(new ConsumeRemoteEventMessage(type, remoteEvent), cancellationToken)
            .ConfigureAwait(false);
        await _bus.DispatchAsync(remoteEvent, cancellationToken)
            .ConfigureAwait(false);

        return new
        {
            accepted = true,
            type,
            eventName = remoteEvent.Name,
            id = remoteEvent.Id
        };
    }
}