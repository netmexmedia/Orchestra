# Orchestra.Component.Webhook

Verifies HMAC-SHA256 webhook signatures, parses incoming payloads into `RemoteEvent` records, and dispatches them asynchronously onto `IMessageBus`.

## Dependencies
- `Orchestra.Contracts.Webhook`
- `Orchestra.Contracts.Messenger`
- `Orchestra.Contracts.Security`
- `Orchestra.Contracts.Service`
- `Orchestra.Component.HttpFoundation`
- `Orchestra.Component.HttpKernel`
- `Orchestra.Component.Routing`

## Basic Usage

```csharp
var parser = new HmacWebhookParser("stripe");
var remoteEvent = parser.Parse(rawBody, headers, secret);
await messageBus.DispatchAsync(remoteEvent);
```

## Key Features & Extension Points
* `HmacWebhookParser`: Performs constant-time SHA-256 signature verification (`X-Hub-Signature-256` or `X-Signature`) and extracts `type`/`event` and `id` fields.
* `WebhookController`: Exposes `POST /webhook/{type}` (`202 Accepted`), reading `WEBHOOK_SECRET_{TYPE}` or `WEBHOOK_SECRET` and dispatching parsed events to `IMessageBus`.
* Custom Parsers: Implement `IWebhookRequestParser` from `Orchestra.Contracts.Webhook`.

## Exceptions (IWebhookException & Orchestra.Contracts.Security)

| Exception                        | Exception                                                                  |
|----------------------------------|----------------------------------------------------------------------------|
| `AuthenticationException`        | A required signature header is missing or fails HMAC verification (`401`). |
| `InvalidWebhookPayloadException` | The incoming webhook request body is not valid JSON (400).                 |
