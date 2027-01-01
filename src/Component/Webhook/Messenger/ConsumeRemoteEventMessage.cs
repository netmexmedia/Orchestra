using Orchestra.Contracts.Webhook;

namespace Orchestra.Component.Webhook.Messenger;

public sealed record ConsumeRemoteEventMessage(string Type, RemoteEvent Event);