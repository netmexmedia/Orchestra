# Orchestra.Component.Notifier

Routes multi-channel notifications (`email`, `chat`, and custom channels) to recipients through `ChannelNotifier`.

## Dependencies
- `Orchestra.Contracts.Notifier`
- `Orchestra.Contracts.Mailer`

## Basic Usage

```csharp
var notifier = new ChannelNotifier([
    new EmailChannel(mailer),
    new WebhookChatChannel("https://slack.com...")
]);

await notifier.SendAsync(
    new Notification("Deploy Complete", "Release v1.2.0 succeeded", Importance: "high", Channels: ["email", "chat"]),
    new Recipient("team@orchestra.dev"));
```

## Key Features & Extension Points
* `ChannelNotifier`: Dispatches notifications sequentially across each channel listed in `Notification.Channels`.
* `EmailChannel`: Formats importance-prefixed emails and sends them via `IMailer`.
* `WebhookChatChannel`: Posts Slack/Discord-compatible JSON payloads (`text` and `content`) or falls back to console logging when unconfigured.
* Custom Channels: Implement `INotificationChannel` from `Orchestra.Contracts.Notifier`.

## Exceptions (`INotifierException`)

| Exception                    | When Thrown                                                                                        |
|------------------------------|----------------------------------------------------------------------------------------------------|
| `ChannelNotFoundException`   | A notification specifies a channel name that is not registered in `ChannelNotifier`.               |
| `NotifierTransportException` | A channel fails to deliver a notification (e.g., missing recipient email or webhook HTTP failure). |
