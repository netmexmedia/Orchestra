# MessengerBundle
Symfony-inspired integration bundle for **Orchestra Messenger**, **Scheduler**, **Mailer**, and **Notifier** components.

## Directory Structure
```text
MessengerBundle/
├── Command/
│   └── MessengerConsumeCommand.cs
├── DependencyInjection/
│   ├── Compiler/
│   │   ├── RegisterMessageHandlersPass.cs
│   │   └── RegisterScheduledTasksPass.cs
│   ├── MessengerExtension.cs
│   ├── MessengerParameters.cs
│   └── MessengerTags.cs
├── Resources/
│   └── config/
│       └── messenger.yaml
└── MessengerBundle.cs
```

## Configuration
Configure the bundle in **config/packages/messenger.yaml** (or via environment variables):
```yaml
messenger:
  mailer_dsn: '%env(MAILER_DSN)%'           # Defaults to "log://default"
  chat_webhook_dsn: '%env(CHAT_WEBHOOK_DSN)%'
```

## Registered Services
| Service / Contract | Implementation       | Description                                                             |
|--------------------|----------------------|-------------------------------------------------------------------------|
| **IMessageBus**    | **MessageBus**       | Dispatches sync and queued async messages to registered handlers        |
| **TaskScheduler**  | **TaskScheduler**    | Manages recurring periodic background tasks                             |
| **IMailer**        | **DsnMailer**        | Sends emails using the configured **%messenger.mailer_dsn%**            |
| **INotifier**      | **ChannelNotifier**  | Routes notifications across **EmailChannel** and **WebhookChatChannel** |

All services are defined in **Resources/config/messenger.yaml** and can be overridden or decorated in your application's **config/services.yaml**.

## Service Tags
### Message Handlers (messenger.message_handler)
Tag any handler class to bind it to **MessageBus** during container compilation:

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
* **messenger:consume [limit]** : Consumes queued asynchronous messages from the message bus (optionally stopping after **limit** messages).
