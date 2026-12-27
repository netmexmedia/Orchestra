# MessengerBundle Guide

**MessengerBundle** integrates Orchestra's **Messenger** (`Envelope`, `IStamp` metadata, `IMiddleware` pipelines, `MultiplierRetryStrategy`, and dead-letter `IFailedMessageTransport`), **Scheduler**, **Mailer**, and **Notifier** components into your application via YAML configuration and DI compiler passes.

## Table of Contents

- [Configuration](#configuration)
- [Synchronous & Asynchronous Messaging](#synchronous--asynchronous-messaging)
- [Envelopes, Stamps & Middleware](#envelopes-stamps--middleware)
- [Retries & Failed Message Transport](#retries--failed-message-transport)
- [Recurring Scheduled Tasks](#recurring-scheduled-tasks)
- [Sending Emails with IMailer](#sending-emails-with-imailer)
- [Multi-Channel Notifications with INotifier](#multi-channel-notifications-with-inotifier)
- [Overriding or Decorating Services](#overriding-or-decorating-services)

---

## Configuration

Enable the bundle in `config/bundles.yaml`:

```yaml
bundles:
  Orchestra.Bundle.MessengerBundle.MessengerBundle: [all]
```

Configure DSN parameters and retry policies in `config/packages/messenger.yaml` (validated automatically against `MessengerConfiguration`, or via environment variables):

```yaml
messenger:
  mailer_dsn: '%env(MAILER_DSN)%'           # Defaults to "log://default"
  chat_webhook_dsn: '%env(CHAT_WEBHOOK_DSN)%'
  retry:
    max_retries: 3
    delay_ms: 1000
    multiplier: 2.0
    max_delay_ms: 60000
```

## Synchronous & Asynchronous Messaging

### 1. Create a Message
Messages are plain C# classes or records carrying the data required by your handler:

```csharp
namespace App.Message;

public sealed record OrderPlaced(Guid OrderId, string CustomerEmail, decimal Total);
```

### 2. Create a Handler
Define a handler class with a public **InvokeAsync** method (or a custom method name configured on the tag):

```csharp
using App.Message;
using Orchestra.Contracts.Mailer;

namespace App.MessageHandler;

public sealed class OrderPlacedHandler(IMailer mailer)
{
    public async Task InvokeAsync(OrderPlaced message, CancellationToken cancellationToken)
    {
        await mailer.SendAsync(
            to: message.CustomerEmail,
            subject: \$"Order #{message.OrderId} confirmed",
            body: \$"Thank you! Total charged: {message.Total:C}",
            cancellationToken: cancellationToken);
    }
}
```

### 3. Register the Handler in **config/services.yaml**
Tag the service with **messenger.message_handler**:

```yaml
services:
  App.MessageHandler.OrderPlacedHandler:
    class: App.MessageHandler.OrderPlacedHandler
    arguments:
      - '@Orchestra.Contracts.Mailer.IMailer'
    tags:
      - { name: messenger.message_handler, priority: 10, async: true }
```

| Tag Attribute | Type       | Default         | Description                                                                        |
|---------------|------------|-----------------|------------------------------------------------------------------------------------|
| **method**    | **string** | **InvokeAsync** | Public method invoked on the handler                                               |
| **message**   | **Type**   | Inferred        | Explicit message type if not inferred from the first parameter                     |
| **priority**  | **int**    | 0               | Execution order when multiple handlers listen to the same message (highest first)  |
| **async**     | **bool**   | **false**       | When **true**, queues the message onto the async channel instead of running inline |

### 4. Dispatch & Consume
Inject **IMessageBus** into any controller or service:

```csharp
using App.Message;
using Orchestra.Contracts.Messenger;

namespace App.Controller;

public sealed class CheckoutController(IMessageBus bus)
{
    public async Task CompleteOrderAsync(Guid orderId, string email, decimal total, CancellationToken ct)
    {
        await bus.DispatchAsync(new OrderPlaced(orderId, email, total), ct);
    }
}
```

Run the worker CLI command to process queued async messages:

```bash
# Consume continuously until stopped (Ctrl+C)
dotnet run -- messenger:consume

# Consume at most 50 messages and exit
dotnet run -- messenger:consume 50
```

## Envelopes, Stamps & Middleware
Attach metadata or delay delivery using `DispatchEnvelopeAsync(...)` and built-in IStamp records (`DelayStamp`, `TransportMessageIdStamp`, `HandledStamp`, `SentStamp`, `ReceivedStamp`):
```csharp
var envelope = await bus.DispatchEnvelopeAsync(
    new OrderPlaced(orderId, email, total),
    [DelayStamp.FromSeconds(30), new TransportMessageIdStamp(orderId.ToString())],
    ct);
```
Implement `IMiddleware` to wrap message dispatches with logging, auditing, or custom stamps. Any service implementing `IMiddleware` is autoconfigured (or tagged with `messenger.middleware`):
```csharp
using Orchestra.Contracts.Messenger;

namespace App.Messenger;

public sealed class AuditMiddleware : IMiddleware
{
    public async Task<Envelope> HandleAsync(Envelope envelope, MiddlewareNext next, CancellationToken cancellationToken = default)
    {
        var result = await next(envelope, cancellationToken);
        return result;
    }
}
```

## Retries & Failed Message Transport
When an async handler throws an exception, `MessageBus` consults `IRetryStrategy` (`MultiplierRetryStrategy`), attaches `RedeliveryStamp`, `DelayStamp`, and `ErrorDetailsStamp`, and re-queues the envelope. Once `max_retries` is exhausted, the envelope is sent to `IFailedMessageTransport` (`InMemoryFailedMessageTransport`).

Manage failed messages from the CLI:
```bash
# List all failed messages
dotnet run -- messenger:failed:show

# Inspect a specific failed message and its stamps
dotnet run -- messenger:failed:show <id>

# Retry one or all failed messages
dotnet run -- messenger:failed:retry <id>
dotnet run -- messenger:failed:retry --all

# Remove one or all failed messages
dotnet run -- messenger:failed:remove <id>
dotnet run -- messenger:failed:remove --all
```

## Recurring Scheduled Tasks
Any message class with a public parameterless constructor can be dispatched automatically on a fixed interval by **TaskScheduler**.

### 1. Define the Task Message & Handler
```csharp
namespace App.Message;

public sealed class PurgeExpiredSessions;
```
```csharp
using App.Message;

namespace App.MessageHandler;

public sealed class PurgeExpiredSessionsHandler
{
    public Task InvokeAsync(PurgeExpiredSessions message, CancellationToken cancellationToken)
    {
        // Clean up expired sessions
        return Task.CompletedTask;
    }
}
```

### 2. Tag Both in config/services.yaml
```yaml
services:
  App.Message.PurgeExpiredSessions:
    class: App.Message.PurgeExpiredSessions
    tags:
      - { name: scheduler.periodic_task, interval: 300, description: 'Purge expired user sessions' }

  App.MessageHandler.PurgeExpiredSessionsHandler:
    class: App.MessageHandler.PurgeExpiredSessionsHandler
    tags:
      - { name: messenger.message_handler }
```

| Tag Attribute   | Type       | Default | Description                            |
|-----------------|------------|---------|----------------------------------------|
| **interval**    | **int**    | **60**  | Interval between runs in seconds       |
| **description** | **string** | ""      | Human-readable summary for diagnostics |


## Sending Emails with **IMailer**
Inject **IMailer** anywhere in your application. By default, **DsnMailer** uses **%messenger.mailer_dsn%** (**log://default** when no DSN is configured):

```csharp
using Orchestra.Contracts.Mailer;

public sealed class PasswordResetService(IMailer mailer)
{
    public Task SendResetLinkAsync(string recipient, string resetUrl, CancellationToken ct)
        => mailer.SendAsync(recipient, "Reset your password", \$"Click here: {resetUrl}", ct);
}
```

## Multi-Channel Notifications with **INotifier**
Inject **INotifier** (**ChannelNotifier** by default) to dispatch alerts across configured channels (**EmailChannel** and **WebhookChatChannel**):

```csharp
using Orchestra.Contracts.Notifier;

public sealed class DeploymentNotifier(INotifier notifier)
{
    public Task NotifyReleaseAsync(string version, CancellationToken ct)
        => notifier.SendAsync(\$"Release {version} deployed successfully.", ct);
}
```

## Overriding or Decorating Services
Because **config/services.yaml** loads after bundle defaults, you can replace any MessengerBundle contract with your own implementation:

```yaml
services:
  App.Mailer.CustomSmtpMailer:
    class: App.Mailer.CustomSmtpMailer

  Orchestra.Contracts.Mailer.IMailer: '@App.Mailer.CustomSmtpMailer'
```