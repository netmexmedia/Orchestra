# MessengerBundle
Symfony-inspired integration bundle for **Orchestra Messenger** (with `Envelope`, `IStamp` metadata, `IMiddleware` pipeline, `IRetryStrategy` exponential backoff, and dead-letter `IFailedMessageTransport`), **Scheduler**, **Mailer**, and **Notifier** components.

## Directory Structure
```text
MessengerBundle/
├── Command/
│   ├── MessengerConsumeCommand.cs
│   ├── MessengerFailedRemoveCommand.cs
│   ├── MessengerFailedRetryCommand.cs
│   └── MessengerFailedShowCommand.cs
├── DependencyInjection/
│   ├── Compiler/
│   │   ├── RegisterMessageHandlersPass.cs
│   │   ├── RegisterMiddlewarePass.cs
│   │   └── RegisterScheduledTasksPass.cs
│   ├── MessengerConfiguration.cs
│   ├── MessengerExtension.cs
│   ├── MessengerParameters.cs
│   └── MessengerTags.cs
├── Resources/
│   └── config/
│       └── messenger.yaml
└── MessengerBundle.cs
```

## Configuration
Configure the bundle in `config/packages/messenger.yaml` (validated automatically against `MessengerConfiguration`, or via environment variables):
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

## Registered Services
| Service / Contract        | Implementation                   | Description                                                                           |
|---------------------------|----------------------------------|---------------------------------------------------------------------------------------|
| `IMessageBus`             | `MessageBus`                     | Dispatches `Envelopes` through `IMiddleware` chains to sync and queued async handlers |
| `IRetryStrategy`          | `MultiplierRetryStrategy`        | Exponential backoff retry policy (`max_retries`, `delay`, `multiplier`, `max_delay`)  |
| `IFailedMessageTransport` | `InMemoryFailedMessageTransport` | Stores failed async envelopes with `ErrorDetailsStamp` for inspection and replay      |
| `TaskScheduler`           | `TaskScheduler`                  | Manages recurring periodic background tasks                                           |
| `IMailer`                 | `DsnMailer`                      | Sends emails using the configured `%messenger.mailer_dsn%`                            |
| `INotifier`               | `ChannelNotifier`                | Routes notifications across `EmailChannel` and `WebhookChatChannel`                   |

All services are defined in `Resources/config/messenger.yaml` and can be overridden or decorated in your application's `config/services.yaml`.

## Service Tags
### Message Handlers (messenger.message_handler)
Tag any handler class to bind it to `MessageBus` during container compilation:

```yaml
services:
  App.MessageHandler.SendWelcomeEmailHandler:
    class: App.MessageHandler.SendWelcomeEmailHandler
    tags:
      - { name: messenger.message_handler, priority: 10, async: true, method: InvokeAsync }
```

* **method** (optional, default: **InvokeAsync**) : Public handler method accepting **(TMessage)** or **(TMessage, CancellationToken)**.
* **message** (optional) : Explicit message Type if not inferred from the first parameter.
* **priority** (optional, default: 0) : Higher values execute first.
* **async** (optional, default: **false**) : Enqueues the message onto the async channel instead of executing inline.

## Bus Middleware (`messenger.middleware`)
Implement `IMiddleware` to wrap message dispatches with logging, validation, or custom `IStamp` enrichment (any service implementing `IMiddleware` is autoconfigured):
```yaml
services:
  App.Messenger.AuditMiddleware:
    class: App.Messenger.AuditMiddleware
    tags:
      - { name: messenger.middleware, priority: 10 }
```


### Periodic Tasks (**scheduler.periodic_task**)
Tag a message class (with a public parameterless constructor) to schedule recurring dispatches:

```yaml
services:
  App.Message.CleanupExpiredTokens:
    class: App.Message.CleanupExpiredTokens
    tags:
      - { name: scheduler.periodic_task, interval: 300, description: 'Purge expired tokens' }
```

* **interval** (optional, default: **60**) : Execution interval in seconds.
* **description** (optional) : Human-readable task summary.

### Console Commands
* `messenger:consume [limit]` : Consumes queued asynchronous messages from the message bus (optionally stopping after limit messages).
* `messenger:failed:show [id]` : Lists failed messages in the dead-letter transport or displays detailed stamps and stack trace for a specific id.
* `messenger:failed:retry [id] [--all]` : Re-queues one or all failed messages back onto the message bus.
* `messenger:failed:remove [id] [--all]` : Deletes one or all failed messages from the dead-letter transport.
